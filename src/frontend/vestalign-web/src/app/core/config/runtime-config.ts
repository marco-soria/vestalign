import { InjectionToken, isDevMode } from '@angular/core';

/** Development token issuer (`POST /dev/token`): no Entra values. */
export interface DevAuthConfig {
  readonly mode: 'dev';
}

/** Microsoft Entra External ID (ADR-0006). Identifiers, not secrets: the SPA is a public client. */
export interface EntraAuthConfig {
  readonly mode: 'entra';
  /** The `VestAlign Web` registration's client id. */
  readonly clientId: string;
  /** `https://<subdomain>.ciamlogin.com/<tenant-id>`. */
  readonly authority: string;
  /** `api://<api-client-id>/access_as_user`. */
  readonly apiScope: string;
  /** A redirect URI registered on `VestAlign Web`, for example `http://localhost:4200`. */
  readonly redirectUri: string;
}

/** Runtime settings read before bootstrap (contract row 10): one build for every environment. */
export interface RuntimeConfig {
  /** The Api origin (`https://...`, no path); empty means same origin (dev proxy, nginx entry container). */
  readonly apiBaseUrl: string;
  readonly auth: DevAuthConfig | EntraAuthConfig;
}

export const RUNTIME_CONFIG = new InjectionToken<RuntimeConfig>('RUNTIME_CONFIG');

/** The committed file; the entry container writes the deployed one at start-up (Brief #7). */
export const RUNTIME_CONFIG_PATH = '/runtime-config.json';

/** Optional, gitignored local override. Requested only by development builds, so production never asks for it. */
export const LOCAL_RUNTIME_CONFIG_PATH = '/runtime-config.local.json';

// Any other key is a mistake, not a setting to ignore.
const KNOWN_KEYS: readonly string[] = ['apiBaseUrl', 'auth'];
const DEV_AUTH_KEYS: readonly string[] = ['mode'];
const ENTRA_AUTH_KEYS: readonly string[] = [
  'mode',
  'clientId',
  'authority',
  'apiScope',
  'redirectUri',
];

export class RuntimeConfigError extends Error {
  constructor(reason: string) {
    super(`The runtime configuration is invalid: ${reason}`);
    this.name = 'RuntimeConfigError';
  }
}

type Fetch = (input: string, init?: RequestInit) => Promise<Response>;

/** Loads the runtime config before bootstrap: the local override when served, otherwise the committed file. */
export async function loadRuntimeConfig(
  fetchFn: Fetch = (input, init) => fetch(input, init),
  devMode: boolean = isDevMode(),
): Promise<RuntimeConfig> {
  const local = devMode ? await tryFetchJson(fetchFn, LOCAL_RUNTIME_CONFIG_PATH) : undefined;
  if (local !== undefined) {
    return parseRuntimeConfig(local);
  }
  const committed = await tryFetchJson(fetchFn, RUNTIME_CONFIG_PATH);
  if (committed === undefined) {
    throw new RuntimeConfigError(`${RUNTIME_CONFIG_PATH} could not be loaded.`);
  }
  return parseRuntimeConfig(committed);
}

/** The parsed JSON body, or undefined when the file is absent. Dev servers answer unknown paths with index.html. */
async function tryFetchJson(fetchFn: Fetch, path: string): Promise<unknown> {
  let response: Response;
  try {
    response = await fetchFn(path, { cache: 'no-store' });
  } catch {
    return undefined;
  }
  if (!response.ok || !(response.headers.get('content-type') ?? '').includes('json')) {
    return undefined;
  }
  try {
    return (await response.json()) as unknown;
  } catch {
    throw new RuntimeConfigError(`${path} is not valid JSON.`);
  }
}

export function parseRuntimeConfig(value: unknown): RuntimeConfig {
  if (!isObject(value)) {
    throw new RuntimeConfigError('the file must contain a JSON object.');
  }
  rejectUnknown(value, KNOWN_KEYS, '');
  return Object.freeze({
    apiBaseUrl: optionalOrigin(value, 'apiBaseUrl'),
    auth: parseAuth(value['auth']),
  });
}

function parseAuth(auth: unknown): DevAuthConfig | EntraAuthConfig {
  if (!isObject(auth)) {
    throw new RuntimeConfigError('"auth" is missing.');
  }
  if (auth['mode'] === 'dev') {
    rejectUnknown(auth, DEV_AUTH_KEYS, 'auth.');
    return Object.freeze({ mode: 'dev' });
  }
  if (auth['mode'] !== 'entra') {
    throw new RuntimeConfigError('"auth.mode" must be "dev" or "entra".');
  }
  rejectUnknown(auth, ENTRA_AUTH_KEYS, 'auth.');
  return Object.freeze({
    mode: 'entra',
    clientId: requiredText(auth, 'clientId'),
    authority: requiredUrl(auth, 'authority'),
    apiScope: requiredText(auth, 'apiScope'),
    redirectUri: requiredUrl(auth, 'redirectUri'),
  });
}

function rejectUnknown(
  config: Record<string, unknown>,
  known: readonly string[],
  prefix: string,
): void {
  const unknown = Object.keys(config).filter((key) => !known.includes(key));
  if (unknown.length > 0) {
    throw new RuntimeConfigError(
      `unknown ${unknown.map((key) => `"${prefix}${key}"`).join(', ')}.`,
    );
  }
}

function requiredText(auth: Record<string, unknown>, key: string): string {
  const value = auth[key];
  if (typeof value !== 'string' || value === '') {
    throw new RuntimeConfigError(`"auth.${key}" is required in entra mode.`);
  }
  // A pasted trailing CR+LF once reached Entra inside the scope (FinGuard, AADSTS500011). The message names the field.
  if (/[\s\p{Cc}]/u.test(value)) {
    throw new RuntimeConfigError(
      `"auth.${key}" must not contain whitespace or control characters.`,
    );
  }
  return value;
}

/** https, or http for localhost only (the local redirect URI registered in Entra). */
function requiredUrl(auth: Record<string, unknown>, key: string): string {
  const value = requiredText(auth, key);
  let url: URL;
  try {
    url = new URL(value);
  } catch {
    throw new RuntimeConfigError(`"auth.${key}" must be an absolute URL.`);
  }
  if (url.protocol !== 'https:' && !(url.protocol === 'http:' && url.hostname === 'localhost')) {
    throw new RuntimeConfigError(`"auth.${key}" must use https (http only for localhost).`);
  }
  return value;
}

/** Empty when absent; otherwise exactly an `https://` origin, so calls never reach a path-prefixed lookalike. */
function optionalOrigin(config: Record<string, unknown>, key: string): string {
  const value = config[key];
  if (value === undefined || value === null || (typeof value === 'string' && value.trim() === '')) {
    return '';
  }
  if (typeof value !== 'string') {
    throw new RuntimeConfigError(`"${key}" must be a string.`);
  }
  let url: URL;
  try {
    url = new URL(value.trim());
  } catch {
    throw new RuntimeConfigError(`"${key}" must be an absolute URL.`);
  }
  if (url.protocol !== 'https:' || url.origin !== value.trim().replace(/\/$/, '')) {
    throw new RuntimeConfigError(
      `"${key}" must be an https origin with no path, for example https://api.example.com.`,
    );
  }
  return url.origin;
}

function isObject(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null && !Array.isArray(value);
}
