import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { MatButton } from '@angular/material/button';
import {
  MatDialogActions,
  MatDialogClose,
  MatDialogContent,
  MatDialogRef,
  MatDialogTitle,
} from '@angular/material/dialog';
import { MatFormField, MatLabel } from '@angular/material/form-field';
import { MatInput } from '@angular/material/input';

/** The word the user types to confirm; case-sensitive, surrounding spaces ignored. */
export const CONFIRM_WORD = 'DELETE';

/** Closes with `true` only after the user typed DELETE; Cancel, Escape and a backdrop click close with nothing. */
@Component({
  selector: 'app-delete-data-dialog',
  imports: [
    MatButton,
    MatDialogActions,
    MatDialogClose,
    MatDialogContent,
    MatDialogTitle,
    MatFormField,
    MatInput,
    MatLabel,
  ],
  template: `
    <h2 mat-dialog-title>Delete your data?</h2>
    <mat-dialog-content>
      <p id="delete-data-warning">
        This permanently deletes your answers, risk profiles and recommendations. It cannot be
        undone. Your sign-in account is not deleted; if you sign in again, you start with no data.
        Type DELETE to confirm.
      </p>
      <mat-form-field subscriptSizing="dynamic">
        <mat-label>Type DELETE</mat-label>
        <input
          #word
          matInput
          autocomplete="off"
          aria-describedby="delete-data-warning"
          (input)="typed.set(word.value)"
        />
      </mat-form-field>
    </mat-dialog-content>
    <mat-dialog-actions align="end">
      <button matButton type="button" mat-dialog-close>Cancel</button>
      <button
        matButton="filled"
        type="button"
        disabledInteractive
        [disabled]="!confirmed()"
        [attr.aria-describedby]="confirmed() ? null : 'delete-data-warning'"
        (click)="confirm()"
      >
        Delete permanently
      </button>
    </mat-dialog-actions>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DeleteDataDialog {
  protected readonly typed = signal('');
  protected readonly confirmed = computed(() => this.typed().trim() === CONFIRM_WORD);

  private readonly ref = inject<MatDialogRef<DeleteDataDialog, boolean>>(MatDialogRef);

  // disabledInteractive keeps the button focusable while disabled, so a click must be checked here too.
  protected confirm(): void {
    if (this.confirmed()) {
      this.ref.close(true);
    }
  }
}
