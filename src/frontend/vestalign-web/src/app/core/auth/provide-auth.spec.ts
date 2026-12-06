import { Provider } from '@angular/core';
import { EntraAuthConfig, RuntimeConfig } from '../config/runtime-config';
import { AuthProvider } from './auth-provider';
import { DevAuthProvider } from './dev-auth-provider';
import { EntraAuthProvider } from './entra-auth-provider';
import { provideAuth } from './provide-auth';

const entra: EntraAuthConfig = {
  mode: 'entra',
  clientId: '00000000-0000-4000-8000-0000000000c1',
  authority: 'https://example.ciamlogin.com/00000000-0000-4000-8000-0000000000e1',
  apiScope: 'api://00000000-0000-4000-8000-0000000000a1/access_as_user',
  redirectUri: 'http://localhost:4200',
};

/** The class registered for AuthProvider, without instantiating it (MSAL is never created here). */
function providerClass(providers: unknown[]): unknown {
  const entry = providers.find(
    (p): p is Provider & { useClass: unknown } =>
      typeof p === 'object' && p !== null && 'provide' in p && p.provide === AuthProvider,
  );
  return entry?.useClass;
}

describe('provideAuth', () => {
  it('selects the development provider in dev mode', async () => {
    const config: RuntimeConfig = { apiBaseUrl: '', auth: { mode: 'dev' } };

    expect(providerClass(await provideAuth(config))).toBe(DevAuthProvider);
  });

  it('selects the Entra provider in entra mode', async () => {
    const config: RuntimeConfig = { apiBaseUrl: '', auth: entra };

    expect(providerClass(await provideAuth(config))).toBe(EntraAuthProvider);
  });
});
