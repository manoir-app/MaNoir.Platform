import { useEffect, useMemo, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { PluginRequirements } from '../components/PluginRequirements';
import { ALL_CATALOG_GROUPS, getCatalogGroups, toCatalogPlugin, type CatalogPlugin } from '../data/pluginCatalog';
import { getInstalledPlugins, getPluginCatalog, getPluginInstallationStatus, installPlugin, refreshPluginCatalog, validatePluginRepository, type InstalledPluginModel, type PluginCatalogResponseModel, type PluginRepositoryValidationModel } from '../lib/api';
import { Button } from '@manoir-app/core-admin-ui-kit/button';
import { PageHeader } from '@manoir-app/core-admin-ui-kit/page-header';

// An installed plugin is matched on its repository URL, or on its id when it declares none.
function isSamePlugin(catalogPlugin: CatalogPlugin, installedPlugin: InstalledPluginModel) {
  const installedRepositoryUrl = normalizeRepositoryUrl(installedPlugin.repositoryUrl);
  return installedRepositoryUrl
    ? installedRepositoryUrl === normalizeRepositoryUrl(catalogPlugin.repositoryUrl)
    : installedPlugin.id.trim().toLocaleLowerCase() === catalogPlugin.id.toLocaleLowerCase();
}

function normalizeRepositoryUrl(repositoryUrl?: string | null) {
  return repositoryUrl?.trim().replace(/\/+$/, '').toLocaleLowerCase();
}

// An installation pulls images and starts containers: allow it several minutes before giving up on following it.
const INSTALLATION_POLL_INTERVAL_MS = 2000;
const INSTALLATION_POLL_ATTEMPTS = 300;

export function PluginCatalogPage() {
  const { t, i18n } = useTranslation();
  const [activeGroup, setActiveGroup] = useState(ALL_CATALOG_GROUPS);
  // Null while the catalog is loading.
  const [pluginCatalog, setPluginCatalog] = useState<CatalogPlugin[] | null>(null);
  const [catalogError, setCatalogError] = useState<string | null>(null);
  const [query, setQuery] = useState('');
  const [selectedPlugin, setSelectedPlugin] = useState<CatalogPlugin | null>(null);
  // Null until the installed list is known, so that no requirement is reported as unsatisfied by mistake.
  const [installedPlugins, setInstalledPlugins] = useState<InstalledPluginModel[] | null>(null);
  const [repositoryValidation, setRepositoryValidation] = useState<PluginRepositoryValidationModel | null>(null);
  const [isValidatingRepository, setIsValidatingRepository] = useState(false);
  const [isInstallingPlugin, setIsInstallingPlugin] = useState(false);
  const [installationMessage, setInstallationMessage] = useState<string | null>(null);
  const [installationMessageKind, setInstallationMessageKind] = useState<'success' | 'error' | null>(null);

  const [catalogResponse, setCatalogResponse] = useState<PluginCatalogResponseModel | null>(null);
  const [isRefreshingCatalog, setIsRefreshingCatalog] = useState(false);

  const language = i18n.resolvedLanguage ?? i18n.language;
  useEffect(() => {
    let isCancelled = false;
    void getPluginCatalog()
      .then((catalog) => {
        if (!isCancelled) setCatalogResponse(catalog);
      })
      .catch(() => {
        if (isCancelled) return;
        setPluginCatalog([]);
        setCatalogError(t('extensions.catalog.loadFailed'));
      });
    return () => { isCancelled = true; };
  }, [t]);

  useEffect(() => {
    if (!catalogResponse) return;
    setPluginCatalog(catalogResponse.plugins.map((entry) => toCatalogPlugin(entry, language)));
    setCatalogError(catalogResponse.syncError ? t('extensions.catalog.syncFailed') : null);
  }, [catalogResponse, language, t]);

  // Asks Gaia to pull its catalog: new plugins and versions show up, nothing is installed.
  async function handleRefreshCatalog() {
    setIsRefreshingCatalog(true);
    try {
      setCatalogResponse(await refreshPluginCatalog());
    } catch {
      setCatalogError(t('extensions.catalog.refreshFailed'));
    } finally {
      setIsRefreshingCatalog(false);
    }
  }

  const catalogSyncedAt = catalogResponse?.syncedAtUtc
    ? new Date(catalogResponse.syncedAtUtc).toLocaleString(language, { dateStyle: 'short', timeStyle: 'short' })
    : null;

  const catalogGroups = useMemo(() => getCatalogGroups(pluginCatalog ?? []), [pluginCatalog]);
  // Catalog folders and categories come from the catalog: show the folder name when no translation exists.
  const translateOrKeep = (key: string, value: string) => (i18n.exists(key) ? String(t(key as never)) : value);
  const groupLabel = (group: string) => translateOrKeep(`extensions.catalogGroups.${group}`, group);
  const categoryLabel = (category: string) => translateOrKeep(`extensions.categories.${category}`, category);

  useEffect(() => {
    let isCancelled = false;
    void getInstalledPlugins()
      .then((plugins) => {
        if (!isCancelled) setInstalledPlugins(plugins);
      })
      .catch(() => {
        // The catalog remains usable when the installed-plugin endpoint is unavailable.
      });
    return () => { isCancelled = true; };
  }, []);

  useEffect(() => {
    const repositoryUrl = selectedPlugin?.repositoryUrl?.trim();
    if (!repositoryUrl) {
      setRepositoryValidation(null);
      setIsValidatingRepository(false);
      return;
    }

    let isCancelled = false;
    setRepositoryValidation(null);
    setIsValidatingRepository(true);
    void validatePluginRepository(repositoryUrl)
      .then((result) => {
        if (!isCancelled) setRepositoryValidation(result);
      })
      .catch(() => {
        if (!isCancelled) {
          setRepositoryValidation({
            repositoryUrl,
            status: 'unavailable',
            exists: false,
            isOfficial: false,
            isSupported: false,
            canInstall: false,
            message: null,
          });
        }
      })
      .finally(() => {
        if (!isCancelled) setIsValidatingRepository(false);
      });

    return () => { isCancelled = true; };
  }, [selectedPlugin]);

  const visiblePlugins = useMemo(() => {
    const normalizedQuery = query.trim().toLocaleLowerCase();
    return (pluginCatalog ?? []).filter((plugin) => {
      const matchesGroup = activeGroup === ALL_CATALOG_GROUPS || plugin.catalogGroup === activeGroup;
      const searchableText = [plugin.displayName, plugin.description, ...plugin.tags].join(' ').toLocaleLowerCase();
      return matchesGroup && (!normalizedQuery || searchableText.includes(normalizedQuery));
    });
  }, [activeGroup, pluginCatalog, query]);

  async function handleInstallPlugin() {
    const repositoryUrl = selectedPlugin?.repositoryUrl?.trim();
    if (!repositoryUrl || !repositoryValidation?.canInstall) return;

    setIsInstallingPlugin(true);
    setInstallationMessage(null);
    setInstallationMessageKind(null);
    try {
      const response = await installPlugin(repositoryUrl);
      setInstallationMessage(response.message ?? t('extensions.catalog.installDialog.accepted'));
      setInstallationMessageKind('success');
      if (!response.operationId) return;

      for (let attempt = 0; attempt < INSTALLATION_POLL_ATTEMPTS; attempt += 1) {
        const status = await getPluginInstallationStatus(response.operationId);
        setInstallationMessage(status.message ?? status.step ?? response.message ?? t('extensions.catalog.installDialog.accepted'));
        if (status.status === 'completed') {
          setInstalledPlugins(await getInstalledPlugins());
          setSelectedPlugin(null);
          return;
        }
        if (status.status === 'failed') {
          throw new Error(status.message ?? t('extensions.catalog.installDialog.failed'));
        }

        await new Promise((resolve) => window.setTimeout(resolve, INSTALLATION_POLL_INTERVAL_MS));
      }

      throw new Error(t('extensions.catalog.installDialog.timeout'));
    } catch (error) {
      setInstallationMessage(error instanceof Error ? error.message : t('extensions.catalog.installDialog.failed'));
      setInstallationMessageKind('error');
    } finally {
      setIsInstallingPlugin(false);
    }
  }

  return (
    <div className="front-extensions-page">
      <PageHeader
        actions={(
          <Button loading={isRefreshingCatalog} size="sm" variant="secondary" onClick={() => void handleRefreshCatalog()}>
            {isRefreshingCatalog ? t('extensions.catalog.refreshing') : t('extensions.catalog.refresh')}
          </Button>
        )}
        description={t('extensions.catalog.description')}
        meta={catalogSyncedAt ? t('extensions.catalog.syncedAt', { date: catalogSyncedAt }) : undefined}
        title={t('extensions.catalog.title')}
        variant="page"
      />

      <section className="front-extensions-toolbar" aria-label={t('extensions.catalog.filtersLabel')}>
        <label className="front-extensions-search">
          <span className="front-sr-only">{t('extensions.catalog.searchLabel')}</span>
          <input
            type="search"
            value={query}
            onChange={(event) => setQuery(event.target.value)}
            placeholder={t('extensions.catalog.searchPlaceholder')}
          />
        </label>
        <div className="front-extensions-tabs" role="tablist" aria-label={t('extensions.catalog.groupsLabel')}>
          {catalogGroups.map((group) => (
            <button
              className={`front-extensions-tab ${activeGroup === group ? 'front-extensions-tab-active' : ''}`}
              key={group}
              onClick={() => setActiveGroup(group)}
              role="tab"
              aria-selected={activeGroup === group}
              type="button"
            >
              {groupLabel(group)}
              <span>{group === ALL_CATALOG_GROUPS ? (pluginCatalog ?? []).length : (pluginCatalog ?? []).filter((plugin) => plugin.catalogGroup === group).length}</span>
            </button>
          ))}
        </div>
      </section>

      <section className="front-plugin-list" aria-live="polite">
        {installationMessage && !selectedPlugin && <p className="front-plugin-repository-status">{installationMessage}</p>}
        {catalogError && <p className="front-plugin-repository-warning" role="status">{catalogError}</p>}
        {pluginCatalog === null && <p className="front-extensions-empty">{t('extensions.catalog.loading')}</p>}
        {visiblePlugins.map((plugin, index) => {
          const installedPlugin = installedPlugins?.find((candidate) => isSamePlugin(plugin, candidate));
          const isInstalled = Boolean(installedPlugin);
          const requiredPluginIds = [...new Set([
            ...(plugin.requires ?? []),
            ...(installedPlugin?.contributions.flatMap((contribution) => contribution.requires ?? []) ?? []),
          ])];
          const hasRepositoryUrl = Boolean(plugin.repositoryUrl?.trim());
          return (
            <article className="front-plugin-row" key={plugin.id}>
              <div className="front-plugin-index">{String(index + 1).padStart(2, '0')}</div>
              <div className="front-plugin-mark">{plugin.displayName.slice(0, 1)}</div>
              <div className="front-plugin-main">
                <div className="front-plugin-heading-row">
                  <h2>{plugin.displayName}</h2>
                  <span className="front-plugin-badge">{isInstalled ? t('extensions.catalog.installed') : t('extensions.catalog.available')}</span>
                </div>
                <p>{plugin.description}</p>
                <div className="front-plugin-meta">
                  <span>{groupLabel(plugin.catalogGroup)}</span>
                  {plugin.category && <span>{categoryLabel(plugin.category)}</span>}
                  <span>{plugin.version}</span>
                </div>
                {installedPlugins && requiredPluginIds.length > 0 && (
                  <div className="front-plugin-requirements">
                    <PluginRequirements installedPlugins={installedPlugins} requiredPluginIds={requiredPluginIds} />
                  </div>
                )}
              </div>
              {isInstalled ? (
                <span className="front-plugin-action-note">{t('extensions.catalog.installed')}</span>
              ) : hasRepositoryUrl ? (
                <Button size="sm" onClick={() => setSelectedPlugin(plugin)}>
                  {t('extensions.catalog.install')}
                </Button>
              ) : (
                <span className="front-plugin-action-note">{t('extensions.catalog.noRepositoryUrl')}</span>
              )}
            </article>
          );
        })}
        {pluginCatalog !== null && visiblePlugins.length === 0 && <p className="front-extensions-empty">{t('extensions.catalog.empty')}</p>}
      </section>

      {selectedPlugin && (
        <div className="front-plugin-dialog-backdrop" role="presentation" onMouseDown={() => !isInstallingPlugin && setSelectedPlugin(null)}>
          <section className="front-plugin-dialog" role="dialog" aria-modal="true" aria-labelledby="plugin-dialog-title" onMouseDown={(event) => event.stopPropagation()}>
            <div className="front-login-page-eyebrow">{t('extensions.catalog.installDialog.eyebrow')}</div>
            <h2 id="plugin-dialog-title">{selectedPlugin.displayName}</h2>
            <p>{selectedPlugin.description}</p>
            {isValidatingRepository && <p className="front-plugin-repository-status">{t('extensions.catalog.installDialog.checkingRepository')}</p>}
            {!isValidatingRepository && repositoryValidation?.status === 'official' && <p className="front-plugin-repository-status front-plugin-repository-status-official">{t('extensions.catalog.installDialog.officialBadge')}</p>}
            {!isValidatingRepository && repositoryValidation?.status === 'nonOfficial' && (
              <div className="front-plugin-repository-warning">
                <strong>{t('extensions.catalog.installDialog.nonOfficialBadge')}</strong>
                <span>{t('extensions.catalog.installDialog.nonOfficialWarning')}</span>
              </div>
            )}
            {!isValidatingRepository && repositoryValidation?.status === 'unsupported' && (
              <div className="front-plugin-repository-warning">
                <strong>{t('extensions.catalog.installDialog.unsupportedBadge')}</strong>
                <span>{t('extensions.catalog.installDialog.unsupportedWarning')}</span>
              </div>
            )}
            {!isValidatingRepository && repositoryValidation?.status === 'notFound' && <p className="front-plugin-repository-warning">{t('extensions.catalog.installDialog.notFound')}</p>}
            {!isValidatingRepository && repositoryValidation?.status === 'unavailable' && <p className="front-plugin-repository-warning">{t('extensions.catalog.installDialog.unavailable')}</p>}
            {installationMessage && <p className={`front-plugin-repository-status front-plugin-repository-status-${installationMessageKind ?? 'success'}`} role="status">{installationMessage}</p>}
            <dl>
              <div><dt>{t('extensions.catalog.installDialog.publisher')}</dt><dd>{selectedPlugin.publisher}</dd></div>
              <div><dt>{t('extensions.catalog.installDialog.version')}</dt><dd>{selectedPlugin.version}</dd></div>
              <div><dt>{t('extensions.catalog.installDialog.repository')}</dt><dd>{selectedPlugin.repositoryUrl ? <a href={selectedPlugin.repositoryUrl} target="_blank" rel="noreferrer">{selectedPlugin.repositoryUrl}</a> : t('extensions.catalog.noRepositoryUrl')}</dd></div>
            </dl>
            <div className="front-plugin-dialog-actions">
              <Button variant="secondary" onClick={() => setSelectedPlugin(null)}>{t('placesPage.dialogs.close')}</Button>
              <Button disabled={!repositoryValidation?.canInstall} loading={isInstallingPlugin} onClick={() => void handleInstallPlugin()}>{isInstallingPlugin ? t('extensions.catalog.installDialog.installing') : t('extensions.catalog.installDialog.install')}</Button>
            </div>
          </section>
        </div>
      )}
    </div>
  );
}