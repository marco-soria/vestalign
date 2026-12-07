import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MatDialog } from '@angular/material/dialog';
import { of } from 'rxjs';
import { IngestionResult, MAX_UPLOAD_BYTES } from '../../core/api/admin-catalog-api';
import { RUNTIME_CONFIG } from '../../core/config/runtime-config';
import { problemDetailsInterceptor } from '../../core/http/problem-details.interceptor';
import { ConfirmDialogData } from './confirm-dialog';
import {
  CHANGED_TEXT,
  InstrumentAdminPanel,
  NO_FILE_TEXT,
  TOO_LARGE_TEXT,
} from './instrument-admin-panel';

describe('InstrumentAdminPanel', () => {
  let backend: HttpTestingController;
  let confirmAnswer: boolean | undefined;
  let dialogData: ConfirmDialogData[];
  let fixture: ComponentFixture<InstrumentAdminPanel>;
  let element: HTMLElement;
  let changes: number;

  beforeEach(() => {
    confirmAnswer = true;
    dialogData = [];
    changes = 0;
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([problemDetailsInterceptor])),
        provideHttpClientTesting(),
        { provide: RUNTIME_CONFIG, useValue: { apiBaseUrl: '' } },
        {
          provide: MatDialog,
          useValue: {
            open: (_: unknown, config: { data: ConfirmDialogData }) => {
              dialogData.push(config.data);
              return { afterClosed: () => of(confirmAnswer) };
            },
          },
        },
      ],
    });
    backend = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(InstrumentAdminPanel);
    fixture.componentRef.setInput('ticker', 'TSTB');
    fixture.componentRef.setInput('isActive', true);
    fixture.componentRef.setInput('etag', '"41"');
    fixture.componentInstance.changed.subscribe(() => changes++);
    fixture.detectChanges();
    element = fixture.nativeElement as HTMLElement;
  });

  afterEach(() => backend.verify());

  const text = (e: Element) => e.textContent?.replace(/\s+/g, ' ').trim();
  const button = (label: string) =>
    Array.from(element.querySelectorAll('button')).find((b) => text(b) === label)!;
  const settle = async () => {
    await new Promise((resolve) => setTimeout(resolve));
    await fixture.whenStable();
  };
  const problem = (status: number, code: string) => ({
    body: { title: 'Rejected', code, status },
    options: { status, statusText: 'Error' },
  });

  const RESULT: IngestionResult = {
    ticker: 'TSTB',
    documentId: '0193a0b0-0000-7000-8000-000000000002',
    hashPrefix: 'abcdef012345',
    pageCount: 3,
    sectionsFound: ['InvestmentObjective', 'PrincipalRisks'],
    missingKinds: ['Performance'],
    warnings: [{ code: 'Prospectus.CitationSectionMissing', kind: 'Performance' }],
    status: 'Created',
  };

  describe('state', () => {
    it('asks for confirmation, then deactivates with If-Match and reports the change', async () => {
      button('Deactivate').click();
      await settle();

      expect(dialogData).toEqual([
        {
          title: 'Deactivate TSTB?',
          message: 'It leaves the default catalog list and is no longer recommended.',
          confirm: 'Deactivate',
        },
      ]);
      const request = backend.expectOne('/api/v1/admin/instruments/TSTB/deactivate');
      expect(request.request.method).toBe('POST');
      expect(request.request.headers.get('If-Match')).toBe('"41"');
      expect(button('Deactivate').getAttribute('aria-disabled')).toBe('true');
      request.flush(null, { status: 204, statusText: 'No Content', headers: { ETag: '"42"' } });
      await settle();

      expect(text(element.querySelector('[role="status"]')!)).toBe('TSTB is now inactive.');
      expect(changes).toBe(1);
    });

    it('activates an inactive instrument', async () => {
      fixture.componentRef.setInput('isActive', false);
      fixture.detectChanges();

      button('Activate').click();
      await settle();

      expect(dialogData[0].confirm).toBe('Activate');
      backend
        .expectOne('/api/v1/admin/instruments/TSTB/activate')
        .flush(null, { status: 204, statusText: 'No Content' });
      await settle();
      expect(changes).toBe(1);
    });

    it('sends nothing when the dialog is cancelled', async () => {
      confirmAnswer = undefined;

      button('Deactivate').click();
      await settle();

      backend.expectNone('/api/v1/admin/instruments/TSTB/deactivate');
      expect(changes).toBe(0);
    });

    it('on 412 asks the page to reload and says the instrument changed', async () => {
      button('Deactivate').click();
      await settle();
      const { body, options } = problem(412, 'Instrument.VersionMismatch');
      backend.expectOne('/api/v1/admin/instruments/TSTB/deactivate').flush(body, options);
      await settle();

      expect(text(element.querySelector('[role="alert"]')!)).toBe(CHANGED_TEXT);
      expect(changes).toBe(1);
    });

    it('keeps the button focusable but unavailable until the ETag is known', async () => {
      fixture.componentRef.setInput('etag', null);
      fixture.detectChanges();

      expect(button('Deactivate').getAttribute('aria-disabled')).toBe('true');
      button('Deactivate').click();
      await settle();
      expect(dialogData).toEqual([]);
    });
  });

  describe('prospectus', () => {
    function choose(file: File) {
      const input = element.querySelector<HTMLInputElement>('input[type="file"]')!;
      Object.defineProperty(input, 'files', { value: [file], configurable: true });
      (input.files as unknown as { item: (i: number) => File }).item = (i) => [file][i];
      input.dispatchEvent(new Event('change'));
      fixture.detectChanges();
    }

    it('accepts only PDFs in the file picker, labelled with the size limit', () => {
      const input = element.querySelector<HTMLInputElement>('#prospectus-file')!;
      expect(input.getAttribute('accept')).toBe('application/pdf');
      expect(text(element.querySelector('label[for="prospectus-file"]')!)).toBe(
        'Prospectus PDF (at most 10 MB)',
      );
    });

    it('fetches and shows the result: status, pages, sections, missing and warnings', async () => {
      button('Fetch prospectus').click();
      fixture.detectChanges();
      expect(button('Fetch prospectus').getAttribute('aria-disabled')).toBe('true');
      expect(button('Upload PDF').getAttribute('aria-disabled')).toBe('true');
      backend.expectOne('/api/v1/admin/instruments/TSTB/prospectus/fetch').flush(RESULT);
      await settle();

      const result = text(element.querySelector('.result')!);
      expect(result).toContain('Created: this file is now the current prospectus.');
      expect(result).toContain('3 pages · 2 sections found');
      expect(Array.from(element.querySelectorAll('.result li')).map(text)).toEqual([
        'Investment objective',
        'Principal risks',
      ]);
      expect(result).toContain('Missing: Performance.');
      expect(result).toContain('A section used for citations was not found: Performance.');
      expect(changes).toBe(1);
    });

    it('uploads the chosen file in the form field "file" and shows Unchanged', async () => {
      const pdf = new File(['%PDF-1.7'], 'sample.pdf', { type: 'application/pdf' });
      choose(pdf);

      button('Upload PDF').click();
      const request = backend.expectOne('/api/v1/admin/instruments/TSTB/prospectus');
      expect((request.request.body as FormData).get('file')).toBeInstanceOf(File);
      request.flush({ ...RESULT, status: 'Unchanged', missingKinds: [], warnings: [] });
      await settle();

      expect(text(element.querySelector('.result')!)).toContain(
        'Unchanged: this file is already the current prospectus.',
      );
    });

    it('rejects a file over 10 MB before sending it', async () => {
      const big = new File(['x'], 'big.pdf', { type: 'application/pdf' });
      Object.defineProperty(big, 'size', { value: MAX_UPLOAD_BYTES + 1 });
      choose(big);

      expect(text(element.querySelector('[role="alert"]')!)).toBe(TOO_LARGE_TEXT);
      button('Upload PDF').click();
      fixture.detectChanges();
      backend.expectNone('/api/v1/admin/instruments/TSTB/prospectus');
      expect(text(element.querySelector('[role="alert"]')!)).toBe(NO_FILE_TEXT);
    });

    it.each([
      [422, 'Prospectus.NotPdf', 'The file is not a PDF.'],
      [
        422,
        'Prospectus.Unreadable',
        'No text could be read from the PDF (a scanned document cannot be ingested).',
      ],
      [413, 'Prospectus.FileTooLarge', 'The file is larger than 10 MB.'],
      [422, 'Prospectus.TooLarge', 'The prospectus at the source is larger than 10 MB.'],
      [422, 'Prospectus.HostNotAllowed', 'The prospectus URL is not on the allowed host.'],
      [422, 'Prospectus.RedirectRejected', 'The prospectus source answered with a redirect.'],
      [
        422,
        'Prospectus.SourceUnavailable',
        'The prospectus source could not be reached. Try again later.',
      ],
      [400, 'Prospectus.FileRequired', 'Choose a PDF file to upload.'],
    ])('shows the text for a %i %s', async (status, code, message) => {
      button('Fetch prospectus').click();
      const { body, options } = problem(status, code);
      backend.expectOne('/api/v1/admin/instruments/TSTB/prospectus/fetch').flush(body, options);
      await settle();

      expect(text(element.querySelector('[role="alert"]')!)).toBe(message);
      expect(changes).toBe(0);
    });

    it('falls back to the generic text for a server error', async () => {
      button('Fetch prospectus').click();
      backend
        .expectOne('/api/v1/admin/instruments/TSTB/prospectus/fetch')
        .flush(null, { status: 500, statusText: 'Server Error' });
      await settle();

      expect(text(element.querySelector('[role="alert"]')!)).toBe(
        'Something went wrong. Please try again.',
      );
    });
  });
});
