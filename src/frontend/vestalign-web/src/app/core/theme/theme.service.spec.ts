import { TestBed } from '@angular/core/testing';
import { THEME_STORAGE_KEY, ThemeService } from './theme.service';

/** A `matchMedia` stand-in whose dark preference the test can flip, firing `change` like the browser. */
function fakeOs(dark: boolean) {
  const listeners: ((event: { matches: boolean }) => void)[] = [];
  const media = {
    matches: dark,
    addEventListener: (_: 'change', listener: (event: { matches: boolean }) => void) =>
      listeners.push(listener),
  };
  Object.defineProperty(window, 'matchMedia', {
    configurable: true,
    value: (query: string) => (query === '(prefers-color-scheme: dark)' ? media : undefined),
  });
  return {
    set(value: boolean) {
      media.matches = value;
      listeners.forEach((listener) => listener({ matches: value }));
    },
  };
}

describe('ThemeService', () => {
  const create = () => TestBed.inject(ThemeService);
  const colorScheme = () => document.documentElement.style.colorScheme;

  beforeEach(() => localStorage.clear());

  afterEach(() => {
    vi.restoreAllMocks();
    Reflect.deleteProperty(window, 'matchMedia');
    document.documentElement.style.colorScheme = '';
  });

  it('starts in system mode and follows the operating system when nothing is stored', () => {
    const os = fakeOs(true);

    const service = create();
    service.apply();

    expect(service.mode()).toBe('system');
    expect(service.effective()).toBe('dark');
    expect(colorScheme()).toBe('light dark');

    os.set(false);
    expect(service.effective()).toBe('light');
  });

  it.each(['light', 'dark'] as const)(
    'reads a stored %s choice and sets color-scheme',
    (stored) => {
      fakeOs(stored === 'light');
      localStorage.setItem(THEME_STORAGE_KEY, stored);

      const service = create();
      service.apply();

      expect(service.mode()).toBe(stored);
      expect(service.effective()).toBe(stored);
      expect(colorScheme()).toBe(stored);
    },
  );

  it('treats an unknown stored value as system', () => {
    localStorage.setItem(THEME_STORAGE_KEY, 'purple');

    expect(create().mode()).toBe('system');
  });

  it('cycles system, light, dark, system and stores each choice', () => {
    fakeOs(false);
    const service = create();
    const seen: string[] = [];

    for (let i = 0; i < 3; i++) {
      service.cycle();
      seen.push(`${service.mode()}:${colorScheme()}:${localStorage.getItem(THEME_STORAGE_KEY)}`);
    }

    expect(seen).toEqual(['light:light:light', 'dark:dark:dark', 'system:light dark:system']);
  });

  it('works without matchMedia', () => {
    expect(create().effective()).toBe('light');
  });

  it('keeps working when storage throws', () => {
    vi.spyOn(Storage.prototype, 'getItem').mockImplementation(() => {
      throw new Error('blocked');
    });
    vi.spyOn(Storage.prototype, 'setItem').mockImplementation(() => {
      throw new Error('blocked');
    });

    const service = create();
    expect(service.mode()).toBe('system');

    service.cycle();

    expect(service.mode()).toBe('light');
    expect(colorScheme()).toBe('light');
  });
});
