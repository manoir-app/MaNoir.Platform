import type { PluginCatalogEntryModel } from '../lib/api';

export interface CatalogPlugin {
  id: string;
  displayName: string;
  description: string;
  publisher: string;
  version: string;
  repositoryUrl?: string;
  /** Publication group of the plugin catalog (its folder). It says nothing about the application domains where the plugin is used. */
  catalogGroup: string;
  category: string | null;
  tags: string[];
  /** Ids of the plugins this one relies on, when the catalog announces them. */
  requires?: string[];
}

export const ALL_CATALOG_GROUPS = 'all';

/** Turns an entry of the catalog Gaia keeps into what the catalog page shows. */
export function toCatalogPlugin(entry: PluginCatalogEntryModel, language: string): CatalogPlugin {
  const contributionLabels = (entry.announcedContributions ?? [])
    .map((contribution) => pickLabel(contribution.labels ?? {}, language))
    .filter((label): label is string => Boolean(label));

  return {
    id: entry.pluginId,
    displayName: entry.displayName?.trim() || entry.pluginId,
    description: entry.description?.trim() || contributionLabels.join(' · '),
    publisher: entry.publisher?.trim() || '—',
    version: entry.version?.trim() || '—',
    repositoryUrl: entry.repositoryUrl ?? undefined,
    catalogGroup: entry.catalogGroup?.trim() || 'Other',
    category: entry.category?.trim() || null,
    tags: contributionLabels,
  };
}

/** The label in the UI language, then its base language, then English, then any. */
function pickLabel(labels: Record<string, string>, language: string) {
  const byKey = new Map(Object.entries(labels).map(([key, value]) => [key.toLocaleLowerCase(), value]));
  const normalizedLanguage = language.toLocaleLowerCase();
  return byKey.get(normalizedLanguage)
    ?? byKey.get(normalizedLanguage.split('-')[0])
    ?? [...byKey.entries()].find(([key]) => key.split('-')[0] === normalizedLanguage.split('-')[0])?.[1]
    ?? byKey.get('en')
    ?? byKey.values().next().value;
}

export function getCatalogGroups(plugins: CatalogPlugin[]) {
  return [ALL_CATALOG_GROUPS, ...new Set(plugins.map((plugin) => plugin.catalogGroup))];
}
