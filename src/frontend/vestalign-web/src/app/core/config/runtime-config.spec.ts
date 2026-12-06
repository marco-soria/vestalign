import {
  LOCAL_RUNTIME_CONFIG_PATH,
  loadRuntimeConfig,
  parseRuntimeConfig,
  RUNTIME_CONFIG_PATH,
  RuntimeConfigError,
} from './runtime-config';
import { renderStartupError } from './startup-error';

const DEV = { mode: 'dev' } as const;

const ENTRA = {
  mode: 'entra',
  clientId: '00000000-0000-4000-8000-0000000000c1',
  authority: 'https://example.ciamlogin.com/00000000-0000-4000-8000-0000000000e1',
  apiScope: 'api://00000000-0000-4000-8000-0000000000a1/access_as_user',
  redirectUri: 'http://localhost:4200',
} as const;

function json(body: unknown): Response {
  return new Response(JSON.stringify(body), { headers: { 'content-type': 'application/json' } });
}

// Dev servers answer unknown paths with index.html and 200.
const html = () => new Response('<!doctype html>', { headers: { 'content-type': 'text/html' } });

function serving(files: Record<string, () => Response>) {
  return vi.fn((path: string) =>
    Promise.resolve(files[path]?.() ?? new Response('', { status: 404 })),
  );
}

describe('loadRuntimeConfig', () => {
  it('returns the typed committed config when no local override exists', async () => {
    const fetchFn = serving({
      [LOCAL_RUNTIME_CONFIG_PATH]: html,
      [RUNTIME_CONFIG_PATH]: () => json({ auth: DEV, apiBaseUrl: '' }),
    });

    expect(await loadRuntimeConfig(fetchFn)).toEqual({ apiBaseUrl: '', auth: DEV });
  });

  it('prefers the local override when it is served', async () => {
    const fetchFn = serving({
      [LOCAL_RUNTIME_CONFIG_PATH]: () =>
        json({ auth: DEV, apiBaseUrl: 'https://api.vestalign.example' }),
      [RUNTIME_CONFIG_PATH]: () => json({ auth: DEV, apiBaseUrl: '' }),
    });

    expect(await loadRuntimeConfig(fetchFn)).toEqual({
      apiBaseUrl: 'https://api.vestalign.example',
      auth: DEV,
    });
    expect(fetchFn).not.toHaveBeenCalledWith(RUNTIME_CONFIG_PATH, expect.anything());
  });

  it('never requests the local override in a production build', async () => {
    const fetchFn = serving({
      [LOCAL_RUNTIME_CONFIG_PATH]: () =>
        json({ auth: DEV, apiBaseUrl: 'https://api.vestalign.example' }),
      [RUNTIME_CONFIG_PATH]: () => json({ auth: DEV, apiBaseUrl: '' }),
    });

    expect(await loadRuntimeConfig(fetchFn, false)).toEqual({ apiBaseUrl: '', auth: DEV });
    expect(fetchFn).not.toHaveBeenCalledWith(LOCAL_RUNTIME_CONFIG_PATH, expect.anything());
  });

  it('fails when the committed file is missing', async () => {
    await expect(loadRuntimeConfig(serving({}))).rejects.toThrow(
      `${RUNTIME_CONFIG_PATH} could not be loaded.`,
    );
  });

  it('fails when a served file is not valid JSON', async () => {
    const fetchFn = serving({
      [RUNTIME_CONFIG_PATH]: () =>
        new Response('{ nope', { headers: { 'content-type': 'application/json' } }),
    });

    await expect(loadRuntimeConfig(fetchFn)).rejects.toThrow('is not valid JSON');
  });

  it('fails on unknown properties', async () => {
    const fetchFn = serving({
      [RUNTIME_CONFIG_PATH]: () =>
        json({ auth: DEV, apiBaseUrl: '', apiBaseURL: 'https://x.example' }),
    });

    await expect(loadRuntimeConfig(fetchFn)).rejects.toThrow('unknown "apiBaseURL"');
  });
});

describe('parseRuntimeConfig', () => {
  it.each([
    [null, 'must contain a JSON object'],
    [[], 'must contain a JSON object'],
    [{}, '"auth" is missing'],
    [{ auth: { mode: 'other' } }, '"auth.mode" must be "dev" or "entra"'],
    [{ auth: { mode: 'dev', clientId: 'x' } }, 'unknown "auth.clientId"'],
    [{ auth: { ...ENTRA, tenant: 'x' } }, 'unknown "auth.tenant"'],
    [{ auth: { ...ENTRA, clientId: '' } }, '"auth.clientId" is required in entra mode'],
    [
      { auth: { ...ENTRA, apiScope: `${ENTRA.apiScope}\r\n` } },
      '"auth.apiScope" must not contain whitespace',
    ],
    [
      { auth: { ...ENTRA, authority: 'example.ciamlogin.com' } },
      '"auth.authority" must be an absolute URL',
    ],
    [
      { auth: { ...ENTRA, authority: 'http://example.ciamlogin.com/t' } },
      '"auth.authority" must use https',
    ],
    [
      { auth: { ...ENTRA, redirectUri: 'http://vestalign.example' } },
      '"auth.redirectUri" must use https',
    ],
    [
      { auth: DEV, apiBaseUrl: 'http://api.vestalign.example' },
      '"apiBaseUrl" must be an https origin',
    ],
    [
      { auth: DEV, apiBaseUrl: 'https://api.vestalign.example/api' },
      '"apiBaseUrl" must be an https origin',
    ],
    [
      { auth: DEV, apiBaseUrl: 'https://user@api.vestalign.example' },
      '"apiBaseUrl" must be an https origin',
    ],
    [{ auth: DEV, apiBaseUrl: '/api' }, '"apiBaseUrl" must be an absolute URL'],
    [{ auth: DEV, apiBaseUrl: 42 }, '"apiBaseUrl" must be a string'],
  ])('rejects %j', (value, reason) => {
    expect(() => parseRuntimeConfig(value)).toThrow(reason);
  });

  it('treats a missing apiBaseUrl as same origin', () => {
    expect(parseRuntimeConfig({ auth: DEV })).toEqual({ apiBaseUrl: '', auth: DEV });
  });

  it('keeps every Entra value', () => {
    expect(parseRuntimeConfig({ auth: ENTRA })).toEqual({ apiBaseUrl: '', auth: ENTRA });
  });

  it('keeps an https Api origin and drops a trailing slash', () => {
    expect(parseRuntimeConfig({ auth: DEV, apiBaseUrl: 'https://api.vestalign.example/' })).toEqual(
      {
        apiBaseUrl: 'https://api.vestalign.example',
        auth: DEV,
      },
    );
  });

  it('returns a read-only config', () => {
    expect(Object.isFrozen(parseRuntimeConfig({ auth: DEV, apiBaseUrl: '' }))).toBe(true);
  });
});

describe('renderStartupError', () => {
  it('replaces the page with an alert naming the configuration problem', () => {
    document.body.innerHTML = '<app-root></app-root>';

    renderStartupError(document, new RuntimeConfigError('unknown "auth".'));

    const alert = document.querySelector('[role="alert"]');
    expect(alert?.querySelector('h1')?.textContent).toBe('VestAlign cannot start');
    expect(alert?.textContent).toContain('unknown "auth".');
    expect(document.querySelector('app-root')).toBeNull();
  });

  it('shows a generic sentence for other errors', () => {
    renderStartupError(document, new Error('internal detail'));

    expect(document.body.textContent).not.toContain('internal detail');
    expect(document.body.textContent).toContain('unexpected error');
  });
});
