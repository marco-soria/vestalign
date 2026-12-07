import { ChangeDetectionStrategy, Component, inject, input, output, signal } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { firstValueFrom } from 'rxjs';
import {
  AdminCatalogApi,
  IngestionResult,
  MAX_UPLOAD_BYTES,
  VERSION_MISMATCH,
} from '../../core/api/admin-catalog-api';
import {
  ingestionStatusText,
  prospectusErrorText,
  sectionLabel,
  warningText,
} from '../../core/catalog/labels';
import { ApiError } from '../../core/http/api-error';
import { errorMessage } from '../../core/http/problem-details.interceptor';
import { ConfirmDialog, ConfirmDialogData } from './confirm-dialog';

export const CHANGED_TEXT = 'This instrument changed. Review it and try again.';
export const TOO_LARGE_TEXT = 'The file is larger than 10 MB.';
export const NO_FILE_TEXT = 'Choose a PDF file to upload.';

/**
 * Catalog-admin actions on one instrument: activate / deactivate with `If-Match` and prospectus ingestion. The page
 * shows it only to admins; the Api enforces `CatalogAdmin` either way. After any change the page reloads the
 * instrument (new state and ETag) and its prospectus status.
 */
@Component({
  selector: 'app-instrument-admin-panel',
  imports: [MatButton],
  templateUrl: './instrument-admin-panel.html',
  styleUrl: './instrument-admin-panel.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class InstrumentAdminPanel {
  readonly ticker = input.required<string>();
  readonly isActive = input.required<boolean>();
  /** The instrument's ETag from its detail response; null until it is known. */
  readonly etag = input<string | null>(null);
  readonly changed = output<void>();

  private readonly api = inject(AdminCatalogApi);
  private readonly dialog = inject(MatDialog);

  protected readonly busy = signal(false);
  protected readonly stateMessage = signal<string | null>(null);
  protected readonly stateError = signal<string | null>(null);
  protected readonly file = signal<File | null>(null);
  protected readonly ingestion = signal<IngestionResult | null>(null);
  protected readonly ingestionError = signal<string | null>(null);

  protected readonly sectionLabel = sectionLabel;
  protected readonly warningText = warningText;
  protected readonly ingestionStatusText = ingestionStatusText;

  protected async changeState(): Promise<void> {
    const etag = this.etag();
    if (this.busy() || etag === null) {
      return;
    }
    const activate = !this.isActive();
    const data: ConfirmDialogData = activate
      ? {
          title: `Activate ${this.ticker()}?`,
          message: 'It returns to the default catalog list and can be recommended again.',
          confirm: 'Activate',
        }
      : {
          title: `Deactivate ${this.ticker()}?`,
          message: 'It leaves the default catalog list and is no longer recommended.',
          confirm: 'Deactivate',
        };
    const confirmed: unknown = await firstValueFrom(
      this.dialog.open(ConfirmDialog, { data }).afterClosed(),
    );
    if (confirmed !== true) {
      return;
    }

    this.busy.set(true);
    this.stateMessage.set(null);
    this.stateError.set(null);
    try {
      await (activate
        ? this.api.activate(this.ticker(), etag)
        : this.api.deactivate(this.ticker(), etag));
      this.stateMessage.set(`${this.ticker()} is now ${activate ? 'active' : 'inactive'}.`);
      this.changed.emit();
    } catch (error: unknown) {
      if (error instanceof ApiError && error.code === VERSION_MISMATCH) {
        this.stateError.set(CHANGED_TEXT);
        this.changed.emit();
      } else {
        this.stateError.set(errorMessage(error));
      }
    } finally {
      this.busy.set(false);
    }
  }

  protected chooseFile(input: HTMLInputElement): void {
    const chosen = input.files?.item(0) ?? null;
    this.ingestionError.set(null);
    if (chosen !== null && chosen.size > MAX_UPLOAD_BYTES) {
      input.value = '';
      this.file.set(null);
      this.ingestionError.set(TOO_LARGE_TEXT);
      return;
    }
    this.file.set(chosen);
  }

  protected fetch(): Promise<void> {
    return this.ingest(() => this.api.fetchProspectus(this.ticker()));
  }

  protected upload(): Promise<void> {
    const file = this.file();
    if (file === null) {
      if (!this.busy()) {
        this.ingestionError.set(NO_FILE_TEXT);
      }
      return Promise.resolve();
    }
    return this.ingest(() => this.api.uploadProspectus(this.ticker(), file));
  }

  private async ingest(call: () => Promise<IngestionResult>): Promise<void> {
    if (this.busy()) {
      return;
    }
    this.busy.set(true);
    this.ingestion.set(null);
    this.ingestionError.set(null);
    try {
      this.ingestion.set(await call());
      this.changed.emit();
    } catch (error: unknown) {
      const code = error instanceof ApiError ? error.code : undefined;
      this.ingestionError.set(prospectusErrorText(code) ?? errorMessage(error));
    } finally {
      this.busy.set(false);
    }
  }
}
