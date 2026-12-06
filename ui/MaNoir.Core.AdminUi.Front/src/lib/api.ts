import { getCoreApiBaseUrl } from '../runtimeConfig';

export interface ProblemDetails {
  type?: string;
  title?: string;
  status?: number;
  detail?: string;
  instance?: string;
  traceId?: string;
}

export interface UserModel {
  id: string;
  isGuest: boolean;
  isMain: boolean;
  name?: string;
  firstName?: string;
  commonName?: string;
  mainEmail?: string;
}

export interface UserAuthenticationRequest {
  userId: string;
  password: string;
}

export interface UserAuthenticationResponse {
  tokenType: string;
  accessToken?: string | null;
  expiresAtUtc?: string;
  user: UserModel;
}

export interface CoreServerHealthInfo {
  meshName: string;
  domainName?: string | null;
  adminUiVersion: string;
  startedAtUtc: string;
  uptimeSeconds: number;
}

export interface AutomationMeshLocalSettings {
  meshId: string;
  publicId?: string | null;
  publicBaseDomain?: string | null;
  languageId?: string | null;
  timeZoneId?: string | null;
  countryId?: string | null;
}

export interface LocationElementPropertiesModel {
  temperature?: number | null;
  humidity?: number | null;
  pressure?: number | null;
  occupancy?: number | null;
  moreProperties?: Record<string, string> | null;
}

export interface LocationPointModel {
  x: number;
  y: number;
}

export interface LocationWallModel {
  points?: LocationPointModel[] | null;
  thickness?: number;
}

export interface LocationRoomModel {
  id: string;
  name: string;
  roomMappingForServices?: Record<string, string[]> | null;
  groupMappingForServices?: Record<string, string[]> | null;
  roomKind: number;
  floorLevel: number;
  properties?: LocationElementPropertiesModel | null;
  shape?: LocationPointModel[] | null;
  walls?: LocationWallModel[] | null;
  measureAggregationRules?: unknown[] | null;
}

export interface LocationZoneModel {
  id: string;
  name: string;
  rooms?: LocationRoomModel[] | null;
  properties?: LocationElementPropertiesModel | null;
  measureAggregationRules?: unknown[] | null;
}

export interface LocationModel {
  id: string;
  name: string;
  hasAutomationsMesh: boolean;
  kind: number;
  coordinates?: {
    longitude: number;
    latitude: number;
  } | null;
  streetAddress?: string | null;
  zipCode?: string | null;
  city?: string | null;
  state?: string | null;
  country?: string | null;
  zones?: LocationZoneModel[] | null;
  properties?: LocationElementPropertiesModel | null;
  measureAggregationRules?: unknown[] | null;
}

export interface AdminNavigationDomainSummary {
  id: string;
  label: string;
  icon: string;
  href?: string | null;
  /** The page belongs to a module's own Admin UI: only a full page load reaches it. */
  isHostedByModule: boolean;
}

export interface AdminNavigationDomainsResponse {
  domains: AdminNavigationDomainSummary[];
}

export interface AdminNavigationPage {
  id: string;
  contributionId: string;
  pluginId: string;
  category: string;
  name: string;
  icon?: string | null;
  label: string;
  href: string;
  /** The page belongs to a module's own Admin UI: only a full page load reaches it. */
  isHostedByModule: boolean;
}

export interface AdminNavigationSection {
  id: string;
  label: string;
  pages: AdminNavigationPage[];
}

export interface AdminDomainNavigationResponse {
  domain: AdminNavigationDomainSummary;
  sections: AdminNavigationSection[];
}

export interface ContributionDefinitionModel {
  id: string;
  pluginId: string;
  kind: string;
  label?: string | null;
  description?: string | null;
  tags: string[];
  /** Ids of the plugins that must be installed, enabled and healthy for this contribution to be exposed. */
  requires?: string[] | null;
  adminUi?: { domains: string[] } | null;
  integration?: { domains: string[] } | null;
}

export interface InstalledPluginModel {
  /** The identifier that other contributions name in their `requires` list. */
  id: string;
  label?: string | null;
  version?: string | null;
  description?: string | null;
  publisher?: string | null;
  repositoryUrl?: string | null;
  isEnabled: boolean;
  isHealthy: boolean;
  deployedComponents: DeployedComponentModel[];
  contributions: ContributionDefinitionModel[];
}

export interface DeployedComponentModel {
  type: string;
  name: string;
  status: DeployedComponentStatus;
  observedAtUtc: string;
}

export type DeployedComponentStatus = 'Unknown' | 'Running' | 'Healthy' | 'Unhealthy' | 'Stopped' | 'Failed';

export interface PluginRepositoryValidationModel {
  repositoryUrl?: string | null;
  status: 'missing' | 'unsupported' | 'notFound' | 'unavailable' | 'official' | 'nonOfficial';
  provider?: string | null;
  exists: boolean;
  isOfficial: boolean;
  isSupported: boolean;
  canInstall: boolean;
  message?: string | null;
}

export interface PluginCatalogEntryModel {
  pluginId: string;
  repositoryUrl?: string | null;
  displayName?: string | null;
  description?: string | null;
  publisher?: string | null;
  version?: string | null;
  catalogGroup?: string | null;
  category?: string | null;
  announcedContributions?: { kind?: string | null; labels?: Record<string, string> | null }[] | null;
}

export interface PluginCatalogResponseModel {
  plugins: PluginCatalogEntryModel[];
  syncedAtUtc?: string | null;
  syncError?: string | null;
}

export interface PluginInstallationResponseModel {
  response?: string | null;
  operationId?: string | null;
  repositoryUrl?: string | null;
  status?: string | null;
  message?: string | null;
}

export interface PluginInstallationStatusModel {
  response?: string | null;
  operationId?: string | null;
  repositoryUrl?: string | null;
  status?: string | null;
  step?: string | null;
  message?: string | null;
}

export type AgentState = 'unknown' | 'starting' | 'ready' | 'degraded' | 'stopping' | 'stopped';

export interface RegisteredAgentModel {
  id: string;
  agentId: string;
  displayName?: string | null;
  meshId: string;
  version?: string | null;
  capabilities: string[];
  state: AgentState;
  statusMessage?: string | null;
  registeredAtUtc: string;
  lastHeartbeatUtc: string;
  updatedAtUtc: string;
}

export interface PlatformLogEntryModel {
  timestampUtc: string;
  message: string;
  labels: Record<string, string>;
}

export interface PlatformLogQueryResponseModel {
  query: string;
  serviceName?: string | null;
  contains?: string | null;
  startUtc: string;
  endUtc: string;
  direction: string;
  limit: number;
  entries: PlatformLogEntryModel[];
}

export class ApiProblemError extends Error {
  constructor(
    public readonly status: number,
    public readonly problem: ProblemDetails,
  ) {
    super(problem.detail ?? problem.title ?? `Request failed with status ${status}.`);
  }
}

const apiBaseUrl = getCoreApiBaseUrl();

export function loginUser(request: UserAuthenticationRequest, isInteractive = true) {
  return requestJson<UserAuthenticationResponse>(`/auth/users/login?isInteractive=${isInteractive ? 'true' : 'false'}`, {
    method: 'POST',
    body: JSON.stringify(request),
  });
}

export function getCurrentUser() {
  return requestJson<UserModel>('/auth/users/me');
}

export function getServerInfo() {
  return requestJson<CoreServerHealthInfo>('/health/server-info');
}

export function getLocalMeshSettings() {
  return requestJson<AutomationMeshLocalSettings>('/system/mesh/local/settings');
}

export function getLocations() {
  return requestJson<LocationModel[]>('/system/locations');
}

export function getLocation(locationId: string) {
  return requestJson<LocationModel>(`/system/locations/${encodeURIComponent(locationId)}`);
}

export function upsertLocation(locationId: string, request: LocationModel) {
  return requestJson<LocationModel>(`/system/locations/${encodeURIComponent(locationId)}`, {
    method: 'PUT',
    body: JSON.stringify(request),
  });
}

export function getAdminNavigationDomains() {
  return requestJson<AdminNavigationDomainsResponse>('/system/admin-navigation');
}

export function getAdminNavigationDomain(domainId: string) {
  return requestJson<AdminDomainNavigationResponse>(`/system/admin-navigation/domains/${encodeURIComponent(domainId)}`);
}

export function getInstalledPlugins() {
  return requestJson<InstalledPluginModel[]>('/system/extensions/installed');
}

/** The plugins Gaia can install, from the catalog it keeps. */
export function getPluginCatalog() {
  return requestJson<PluginCatalogResponseModel>('/system/extensions/catalog');
}

/** Asks Gaia to pull its catalog (new plugins and versions), then returns it. Nothing is installed. */
export function refreshPluginCatalog() {
  return requestJson<PluginCatalogResponseModel>('/system/extensions/catalog/refresh', { method: 'POST' });
}

export function validatePluginRepository(repositoryUrl: string) {
  return requestJson<PluginRepositoryValidationModel>(`/system/extensions/repositories/validate?repositoryUrl=${encodeURIComponent(repositoryUrl)}`);
}

export function installPlugin(repositoryUrl: string) {
  return requestJson<PluginInstallationResponseModel>('/system/extensions/install', {
    method: 'POST',
    body: JSON.stringify({ repositoryUrl }),
  });
}

export function getRegisteredAgents(meshId?: string) {
  const search = meshId ? `?meshId=${encodeURIComponent(meshId)}` : '';
  return requestJson<RegisteredAgentModel[]>(`/system/agents${search}`);
}

export function getRegisteredAgent(agentId: string, meshId = 'local') {
  const search = meshId ? `?meshId=${encodeURIComponent(meshId)}` : '';
  return requestJson<RegisteredAgentModel>(`/system/agents/${encodeURIComponent(agentId)}${search}`);
}

export function getLogServices() {
  return requestJson<string[]>('/system/logs/services');
}

export function getLogEntries(request: {
  serviceName?: string;
  contains?: string;
  limit?: number;
  direction?: 'backward' | 'forward';
  startUtc?: string;
  endUtc?: string;
}) {
  const search = new URLSearchParams();

  if (request.serviceName) {
    search.set('serviceName', request.serviceName);
  }

  if (request.contains) {
    search.set('contains', request.contains);
  }

  if (request.limit) {
    search.set('limit', String(request.limit));
  }

  if (request.direction) {
    search.set('direction', request.direction);
  }

  if (request.startUtc) {
    search.set('startUtc', request.startUtc);
  }

  if (request.endUtc) {
    search.set('endUtc', request.endUtc);
  }

  const suffix = search.size > 0 ? `?${search.toString()}` : '';
  return requestJson<PlatformLogQueryResponseModel>(`/system/logs/entries${suffix}`);
}

export function logoutUser() {
  return requestVoid('/auth/users/logout', {
    method: 'POST',
  });
}

async function requestJson<T>(path: string, init?: RequestInit): Promise<T> {
  const response = await fetch(buildUrl(path), withDefaults(init));
  if (!response.ok) {
    throw await createProblemError(response);
  }

  return (await response.json()) as T;
}

async function requestVoid(path: string, init?: RequestInit): Promise<void> {
  const response = await fetch(buildUrl(path), withDefaults(init));
  if (!response.ok) {
    throw await createProblemError(response);
  }
}

function withDefaults(init?: RequestInit): RequestInit {
  const headers = new Headers(init?.headers);
  if (init?.body && !headers.has('Content-Type')) {
    headers.set('Content-Type', 'application/json');
  }

  if (!headers.has('Accept')) {
    headers.set('Accept', 'application/json, application/problem+json');
  }

  return {
    credentials: 'include',
    ...init,
    headers,
  };
}

function buildUrl(path: string) {
  return `${apiBaseUrl}${path}`;
}

async function createProblemError(response: Response) {
  let problem: ProblemDetails | null = null;

  try {
    problem = (await response.json()) as ProblemDetails;
  } catch {
    problem = null;
  }

  return new ApiProblemError(response.status, problem ?? { status: response.status, title: 'Request failed' });
}

export function getPluginInstallationStatus(operationId: string) {
  return requestJson<PluginInstallationStatusModel>(`/system/extensions/install/${encodeURIComponent(operationId)}`);
}