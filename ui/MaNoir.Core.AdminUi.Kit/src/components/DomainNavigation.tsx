import * as React from 'react';
import { cx } from '../lib/cx';
import { DomainIcon } from './DomainIcon';
import { ShellHeader } from './ShellHeader';
import styles from './DomainNavigation.module.css';

/** The settings domain is reached through the gear action, not through the domain switcher. */
export const SETTINGS_DOMAIN_ID = 'settings';

/** Where the Core API is published on a MaNoir installation (the Core Admin UI is deployed under /platform). */
export const DEFAULT_CORE_API_BASE_URL = '/platform/api/core';

/** One application domain, as returned by the Core API navigation endpoint. */
export interface AdminNavigationDomain {
  id: string;
  label: string;
  icon?: string | null;
  href?: string | null;
  /** The landing page belongs to a module's own Admin UI: only a full page load reaches it. */
  isHostedByModule?: boolean;
}

export type AdminNavigationDomainsState = 'loading' | 'ready' | 'error';

/**
 * Loads the application domains the signed-in user can see, from the Core API.
 * The Core session cookie is sent along, so a module Admin UI served from the same site gets the same navigation.
 */
export function useAdminNavigationDomains(coreApiBaseUrl: string = DEFAULT_CORE_API_BASE_URL) {
  const [domains, setDomains] = React.useState<AdminNavigationDomain[]>([]);
  const [state, setState] = React.useState<AdminNavigationDomainsState>('loading');

  React.useEffect(() => {
    const controller = new AbortController();
    setState('loading');

    void fetch(`${coreApiBaseUrl.replace(/\/+$/, '')}/system/admin-navigation`, {
      credentials: 'include',
      headers: { Accept: 'application/json' },
      signal: controller.signal,
    })
      .then(async (response) => {
        if (!response.ok) {
          throw new Error(`The Core navigation answered ${response.status}.`);
        }

        const payload = (await response.json()) as { domains?: AdminNavigationDomain[] };
        setDomains(payload.domains ?? []);
        setState('ready');
      })
      .catch((error: unknown) => {
        if (error instanceof DOMException && error.name === 'AbortError') {
          return;
        }

        // Without the Core (for example a module served alone in development), the header simply stays empty.
        setDomains([]);
        setState('error');
      });

    return () => controller.abort();
  }, [coreApiBaseUrl]);

  return { domains, state };
}

/** One page of a domain section, as returned by the Core API. */
export interface AdminNavigationDomainPage {
  id: string;
  label: string;
  name: string;
  category?: string;
  icon?: string | null;
  href: string;
  isHostedByModule?: boolean;
}

/** One section of a domain: the pages of every installed module that publishes into it, merged by category. */
export interface AdminNavigationDomainSection {
  id: string;
  label: string;
  pages: AdminNavigationDomainPage[];
}

/**
 * Loads the merged sections of one domain from the Core API, so that every module of the domain
 * shows the same menu instead of its own hard-coded one.
 */
export function useAdminNavigationDomain(domainId: string, coreApiBaseUrl: string = DEFAULT_CORE_API_BASE_URL) {
  const [sections, setSections] = React.useState<AdminNavigationDomainSection[]>([]);
  const [state, setState] = React.useState<AdminNavigationDomainsState>('loading');

  React.useEffect(() => {
    const controller = new AbortController();
    setState('loading');

    void fetch(`${coreApiBaseUrl.replace(/\/+$/, '')}/system/admin-navigation/domains/${encodeURIComponent(domainId)}`, {
      credentials: 'include',
      headers: { Accept: 'application/json' },
      signal: controller.signal,
    })
      .then(async (response) => {
        if (!response.ok) {
          throw new Error(`The Core navigation answered ${response.status}.`);
        }

        const payload = (await response.json()) as { sections?: AdminNavigationDomainSection[] };
        setSections(payload.sections ?? []);
        setState('ready');
      })
      .catch((error: unknown) => {
        if (error instanceof DOMException && error.name === 'AbortError') {
          return;
        }

        // The caller keeps its own fallback menu when the Core cannot be reached.
        setSections([]);
        setState('error');
      });

    return () => controller.abort();
  }, [coreApiBaseUrl, domainId]);

  return { sections, state };
}

export interface DomainSectionNavigationOptions {
  /** The full browser path, for example window.location.pathname. */
  currentPath: string;
  /** The public prefix of the current module (for example /inventory): pages under it are handled in place. */
  modulePathPrefix?: string | null;
  /** Opens a page of the current module; receives the path without the module prefix. */
  navigate: (pathWithoutPrefix: string) => void;
  /** Icon of a section, given its first page. */
  iconFor?: (section: AdminNavigationDomainSection, firstPage: AdminNavigationDomainPage) => React.ReactNode;
}

export interface DomainSectionEntry {
  id: string;
  label: string;
  icon?: React.ReactNode;
  active: boolean;
  href: string;
  onClick?: (event: React.MouseEvent<HTMLElement>) => void;
}

export interface DomainSectionNavigation {
  /** One sidebar entry per section. */
  entries: DomainSectionEntry[];
  /** The pages of the active section, to show as tabs (empty when it has a single page). */
  tabs: { id: string; label: string; active: boolean; href: string; onClick?: (event: React.MouseEvent<HTMLElement>) => void }[];
}

/** Turns the merged sections of a domain into sidebar entries and tabs. Pages of other modules are plain links. */
export function buildDomainSectionNavigation(sections: AdminNavigationDomainSection[], options: DomainSectionNavigationOptions): DomainSectionNavigation {
  const prefix = (options.modulePathPrefix ?? '').replace(/\/+$/, '');
  const current = options.currentPath.replace(/\/+$/, '') || '/';
  const isHere = (href: string) => (href.replace(/\/+$/, '') || '/') === current;
  const handledInPlace = (href: string) => Boolean(prefix) && href.startsWith(`${prefix}/`);
  const onClickFor = (href: string) => handledInPlace(href)
    ? (event: React.MouseEvent<HTMLElement>) => {
        event.preventDefault();
        options.navigate(href.slice(prefix.length) || '/');
      }
    : undefined;

  const visible = sections.filter((section) => section.pages.length > 0);
  const entries = visible.map((section) => {
    const [firstPage] = section.pages;
    return {
      id: section.id,
      label: section.label,
      icon: options.iconFor?.(section, firstPage),
      active: section.pages.some((page) => isHere(page.href)),
      href: firstPage.href,
      onClick: onClickFor(firstPage.href),
    };
  });

  const activeSection = visible.find((section) => section.pages.some((page) => isHere(page.href)));
  const tabs = activeSection && activeSection.pages.length > 1
    ? activeSection.pages.map((page) => ({ id: page.id, label: page.label, active: isHere(page.href), href: page.href, onClick: onClickFor(page.href) }))
    : [];

  return { entries, tabs };
}

export interface DomainSwitcherProps<TDomain extends AdminNavigationDomain = AdminNavigationDomain> {
  domains: TDomain[];
  activeDomainId?: string | null;
  /**
   * Handles a domain inside the current application (client-side navigation) and returns true,
   * or returns false to let the browser follow the domain link. Leave it out to always follow the link.
   */
  onNavigate?: (domain: TDomain) => boolean;
  /** Turns a domain into its display label, for example to translate the declared domains. */
  resolveLabel?: (domain: TDomain) => React.ReactNode;
  'aria-label'?: string;
  overflowLabel?: React.ReactNode;
  compactBreakpoint?: number;
  className?: string;
}

/** The application domains of the top bar, the settings domain excepted. */
export function DomainSwitcher<TDomain extends AdminNavigationDomain>({
  domains,
  activeDomainId,
  onNavigate,
  resolveLabel,
  'aria-label': ariaLabel = 'Changement de domaine',
  overflowLabel = 'Plus',
  compactBreakpoint = 760,
  className,
}: DomainSwitcherProps<TDomain>) {
  const items = domains
    .filter((domain) => domain.id !== SETTINGS_DOMAIN_ID)
    .map((domain) => {
      const href = domain.href ?? undefined;
      const handledInPlace = Boolean(href && onNavigate && !leavesApplication(domain));

      return {
        id: domain.id,
        active: domain.id === activeDomainId,
        icon: <DomainIcon kind={domain.icon} />,
        label: resolveLabel ? resolveLabel(domain) : domain.label,
        // A domain handled in place gets no href, so the browser does not follow it as well.
        href: handledInPlace ? undefined : href,
        onSelect: handledInPlace
          ? () => {
              if (!onNavigate?.(domain) && href) {
                window.location.assign(href);
              }
            }
          : undefined,
      };
    });

  return (
    <ShellHeader
      aria-label={ariaLabel}
      className={cx(styles.switcher, className)}
      compactBreakpoint={compactBreakpoint}
      items={items}
      overflowLabel={overflowLabel}
    />
  );
}

export interface SettingsDomainButtonProps<TDomain extends AdminNavigationDomain = AdminNavigationDomain> {
  domains: TDomain[];
  activeDomainId?: string | null;
  /** Same contract as {@link DomainSwitcherProps.onNavigate}. */
  onNavigate?: (domain: TDomain) => boolean;
  label?: string;
  className?: string;
}

/** The gear action of the top bar, which opens the settings domain. Renders nothing when the user cannot see it. */
export function SettingsDomainButton<TDomain extends AdminNavigationDomain>({ domains, activeDomainId, onNavigate, label = 'Réglages', className }: SettingsDomainButtonProps<TDomain>) {
  const settings = domains.find((domain) => domain.id === SETTINGS_DOMAIN_ID);
  if (!settings?.href) {
    return null;
  }

  const href = settings.href;
  const common = {
    'aria-current': settings.id === activeDomainId ? ('page' as const) : undefined,
    'aria-label': label,
    className: cx(styles.settings, className),
    title: label,
  };

  if (onNavigate && !leavesApplication(settings)) {
    return (
      <button
        {...common}
        onClick={() => {
          if (!onNavigate(settings)) {
            window.location.assign(href);
          }
        }}
        type="button"
      >
        <GearIcon />
      </button>
    );
  }

  return (
    <a {...common} href={href}>
      <GearIcon />
    </a>
  );
}

/** Other sites and the modules' own Admin UIs are only reached with a full page load. */
function leavesApplication(domain: AdminNavigationDomain) {
  return Boolean(domain.isHostedByModule || (domain.href && /^https?:\/\//i.test(domain.href)));
}

function GearIcon() {
  return (
    <svg aria-hidden="true" fill="none" stroke="currentColor" strokeLinecap="round" strokeLinejoin="round" strokeWidth={1.6} viewBox="0 0 24 24">
      <path d="M12.22 2h-.44a2 2 0 0 0-2 2v.18a2 2 0 0 1-1 1.73l-.43.25a2 2 0 0 1-2 0l-.15-.08a2 2 0 0 0-2.73.73l-.22.38a2 2 0 0 0 .73 2.73l.15.1a2 2 0 0 1 1 1.72v.51a2 2 0 0 1-1 1.74l-.15.09a2 2 0 0 0-.73 2.73l.22.38a2 2 0 0 0 2.73.73l.15-.08a2 2 0 0 1 2 0l.43.25a2 2 0 0 1 1 1.73V20a2 2 0 0 0 2 2h.44a2 2 0 0 0 2-2v-.18a2 2 0 0 1 1-1.73l.43-.25a2 2 0 0 1 2 0l.15.08a2 2 0 0 0 2.73-.73l.22-.39a2 2 0 0 0-.73-2.73l-.15-.08a2 2 0 0 1-1-1.74v-.5a2 2 0 0 1 1-1.74l.15-.09a2 2 0 0 0 .73-2.73l-.22-.38a2 2 0 0 0-2.73-.73l-.15.08a2 2 0 0 1-2 0l-.43-.25a2 2 0 0 1-1-1.73V4a2 2 0 0 0-2-2z" />
      <circle cx="12" cy="12" r="3" />
    </svg>
  );
}
