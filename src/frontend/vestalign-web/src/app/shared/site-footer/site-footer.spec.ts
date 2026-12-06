import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { copyrightYears } from './copyright-years';
import { LICENSE_URL, REPOSITORY_URL, SiteFooter } from './site-footer';

describe('copyrightYears', () => {
  it('shows the first year alone in 2026', () => {
    expect(copyrightYears(2026)).toBe('2026');
  });

  it('shows a range afterwards', () => {
    expect(copyrightYears(2027)).toBe('2026–2027');
  });
});

describe('SiteFooter', () => {
  beforeEach(() => TestBed.configureTestingModule({ providers: [provideRouter([])] }));

  const render = () => {
    const fixture = TestBed.createComponent(SiteFooter);
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  };

  it('shows the credits and the links', () => {
    const text = render().querySelector('footer p')?.textContent?.replace(/\s+/g, ' ').trim();

    expect(text).toMatch(
      /^© 2026(–\d{4})? Marco Soria · MIT License \(opens in a new tab\) · Source on GitHub \(opens in a new tab\) · Methodology$/,
    );
  });

  it('links to the methodology page', () => {
    expect(render().querySelector('a[href="/methodology"]')?.textContent).toBe('Methodology');
  });

  it('opens the license and the source in a new tab without an opener', () => {
    const links = Array.from(render().querySelectorAll('a[target]'));

    expect(links.map((a) => a.getAttribute('href'))).toEqual([LICENSE_URL, REPOSITORY_URL]);
    for (const link of links) {
      expect(link.getAttribute('rel')).toBe('noopener noreferrer');
    }
  });
});
