import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { firstValueFrom } from 'rxjs';
import { MeApi } from '../../core/api/me-api';
import { AuthService } from '../../core/auth/auth.service';
import { errorMessage } from '../../core/http/problem-details.interceptor';
import { DeleteDataDialog } from './delete-data-dialog';

/** Long enough to read the confirmation before the sign-out navigates away. */
export const SIGN_OUT_DELAY_MS = 2500;

/** What VestAlign stores about the signed-in user, and `DELETE /api/v1/me` behind a typed confirmation. */
@Component({
  selector: 'app-your-data-page',
  imports: [MatButton],
  templateUrl: './your-data-page.html',
  styleUrl: './your-data-page.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export default class YourDataPage {
  private readonly me = inject(MeApi);
  private readonly auth = inject(AuthService);
  private readonly dialog = inject(MatDialog);

  protected readonly busy = signal(false);
  protected readonly deleted = signal(false);
  protected readonly error = signal<string | null>(null);

  protected async deleteData(): Promise<void> {
    if (this.busy() || this.deleted()) {
      return;
    }
    const confirmed: unknown = await firstValueFrom(
      this.dialog.open(DeleteDataDialog, { autoFocus: 'input' }).afterClosed(),
    );
    if (confirmed !== true) {
      return;
    }

    this.busy.set(true);
    this.error.set(null);
    try {
      await this.me.deleteMine();
      this.deleted.set(true);
      setTimeout(() => this.auth.signOut(), SIGN_OUT_DELAY_MS);
    } catch (error: unknown) {
      this.error.set(errorMessage(error));
    } finally {
      this.busy.set(false);
    }
  }
}
