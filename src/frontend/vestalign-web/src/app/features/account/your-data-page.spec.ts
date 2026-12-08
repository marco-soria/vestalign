import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MatDialog } from '@angular/material/dialog';
import { of } from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';
import { RUNTIME_CONFIG } from '../../core/config/runtime-config';
import { problemDetailsInterceptor } from '../../core/http/problem-details.interceptor';
import YourDataPage, { SIGN_OUT_DELAY_MS } from './your-data-page';

describe('YourDataPage', () => {
  let backend: HttpTestingController;
  let confirmAnswer: boolean | undefined;
  let dialogs: number;
  let signOuts: number;
  let fixture: ComponentFixture<YourDataPage>;
  let element: HTMLElement;

  beforeEach(() => {
    confirmAnswer = true;
    dialogs = 0;
    signOuts = 0;
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([problemDetailsInterceptor])),
        provideHttpClientTesting(),
        { provide: RUNTIME_CONFIG, useValue: { apiBaseUrl: '' } },
        { provide: AuthService, useValue: { signOut: () => signOuts++ } },
        {
          provide: MatDialog,
          useValue: {
            open: () => {
              dialogs++;
              return { afterClosed: () => of(confirmAnswer) };
            },
          },
        },
      ],
    });
    backend = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(YourDataPage);
    fixture.detectChanges();
    element = fixture.nativeElement as HTMLElement;
  });

  afterEach(() => {
    backend.verify();
    vi.useRealTimers();
  });

  const text = (e: Element | null) => e?.textContent?.replace(/\s+/g, ' ').trim();
  const deleteButton = () =>
    Array.from(element.querySelectorAll('button')).find((b) => text(b) === 'Delete my data');
  const settle = async () => {
    await Promise.resolve();
    await fixture.whenStable();
    fixture.detectChanges();
  };

  it('says what is stored and offers the delete button', () => {
    expect(text(element.querySelector('h1'))).toBe('Your data');
    expect(text(element.querySelector('p'))).toBe(
      'VestAlign stores your sign-in identifier, your questionnaire answers, your risk profiles and your recommendations. It stores no name and no email address.',
    );
    expect(deleteButton()).toBeDefined();
  });

  it('sends nothing when the dialog is cancelled', async () => {
    confirmAnswer = undefined;

    deleteButton()!.click();
    await settle();

    expect(dialogs).toBe(1);
    backend.expectNone('/api/v1/me');
    expect(deleteButton()).toBeDefined();
  });

  it('deletes after confirmation, shows the result and then signs out', async () => {
    deleteButton()!.click();
    await settle();
    // Fake timers only from here: whenStable() needs the real ones.
    vi.useFakeTimers();
    backend
      .expectOne({ method: 'DELETE', url: '/api/v1/me' })
      .flush(null, { status: 204, statusText: 'No Content' });
    await vi.advanceTimersByTimeAsync(0);
    fixture.detectChanges();

    expect(text(element.querySelector('[role="status"]'))).toBe('Your data has been deleted.');
    expect(deleteButton()).toBeUndefined();
    expect(signOuts).toBe(0);
    await vi.advanceTimersByTimeAsync(SIGN_OUT_DELAY_MS);
    expect(signOuts).toBe(1);
  });

  it('shows the error and keeps the button when the deletion fails', async () => {
    deleteButton()!.click();
    await settle();
    backend
      .expectOne({ method: 'DELETE', url: '/api/v1/me' })
      .flush(
        { title: 'Too many requests', status: 429 },
        { status: 429, statusText: 'Too Many Requests', headers: { 'Retry-After': '12' } },
      );
    await settle();

    expect(text(element.querySelector('[role="alert"]'))).toBe(
      'Too many requests. Try again in 12 seconds.',
    );
    expect(deleteButton()).toBeDefined();
    expect(signOuts).toBe(0);
  });
});
