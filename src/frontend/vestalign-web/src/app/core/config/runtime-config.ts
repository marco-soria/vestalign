import { InjectionToken, isDevMode } from '@angular/core';

/** Runtime settings read before bootstrap (contract row 10): one build for every environment. */
export interface RuntimeConfig {
  /** The Api origin (`https://...`, no path); empty means same origin (dev proxy, nginx entry container). */
  readonly apiBaseUrl: string;
}

export const RUNTIME_CONFIG = new InjectionToken<RuntimeConfig>('RUNTIME_CONFIG');

/** The committed file; the entry container writes the deployed one at start-up (Brief #7). */
export const RUNTIME_CONFIG_PATH = '/runtime-config.json';

/** Optional, gitignored local override. Requested only by development builds, so production never asks for it. */
export const LOCAL_RUNTIME_CONFIG_PATH = '/runtime-config.local.json';

// The `auth` section arrives with Brief #6; until then any other key is a mistake, not a setting to ignore.
const KNOWN_KEYS: readonly string[] = ['apiBaseUrl'];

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
  const unknown = Object.keys(value).filter((key) => !KNOWN_KEYS.includes(key));
  if (unknown.length > 0) {
    throw new RuntimeConfigError(`unknown ${unknown.map((key) => `"${key}"`).join(', ')}.`);
  }
  return Object.freeze({ apiBaseUrl: optionalOrigin(value, 'apiBaseUrl') });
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
