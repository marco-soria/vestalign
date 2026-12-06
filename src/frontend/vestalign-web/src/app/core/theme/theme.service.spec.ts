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

  it('follows the operating system live when nothing is stored', () => {
    const os = fakeOs(true);

    const service = create();
    service.apply();

    expect(service.effective()).toBe('dark');
    expect(colorScheme()).toBe('light dark');

    os.set(false);
    expect(service.effective()).toBe('light');
  });

  it.each(['light', 'dark'] as const)(
    'reads a stored %s choice over the operating system and sets color-scheme',
    (stored) => {
      fakeOs(stored === 'light');
      localStorage.setItem(THEME_STORAGE_KEY, stored);

      const service = create();
      service.apply();

      expect(service.effective()).toBe(stored);
      expect(colorScheme()).toBe(stored);
    },
  );

  it.each(['system', 'purple'])(
    'ignores a stored %s and follows the operating system',
    (stored) => {
      fakeOs(true);
      localStorage.setItem(THEME_STORAGE_KEY, stored);

      const service = create();
      service.apply();

      expect(service.effective()).toBe('dark');
      expect(colorScheme()).toBe('light dark');
    },
  );

  it.each([
    [false, 'dark'],
    [true, 'light'],
  ] as const)('toggles from what is on screen (OS dark: %s) and stores %s', (osDark, expected) => {
    fakeOs(osDark);
    const service = create();

    service.toggle();

    expect(service.effective()).toBe(expected);
    expect(colorScheme()).toBe(expected);
    expect(localStorage.getItem(THEME_STORAGE_KEY)).toBe(expected);

    service.toggle();

    const back = expected === 'dark' ? 'light' : 'dark';
    expect(service.effective()).toBe(back);
    expect(localStorage.getItem(THEME_STORAGE_KEY)).toBe(back);
  });

  it('works without matchMedia', () => {
    expect(create().effective()).toBe('light');
  });

  it('still toggles for the page when storage throws', () => {
    vi.spyOn(Storage.prototype, 'getItem').mockImplementation(() => {
      throw new Error('blocked');
    });
    vi.spyOn(Storage.prototype, 'setItem').mockImplementation(() => {
      throw new Error('blocked');
    });

    const service = create();
    expect(service.effective()).toBe('light');

    service.toggle();

    expect(service.effective()).toBe('dark');
    expect(colorScheme()).toBe('dark');
  });
});
