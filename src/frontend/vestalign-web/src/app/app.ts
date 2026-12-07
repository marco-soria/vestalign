import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { MatAnchor, MatButton, MatIconButton } from '@angular/material/button';
import { MatIcon } from '@angular/material/icon';
import { MatToolbar } from '@angular/material/toolbar';
import { RouterLink, RouterOutlet } from '@angular/router';
import { MeApi } from './core/api/me-api';
import { AuthService } from './core/auth/auth.service';
import { ThemeService } from './core/theme/theme.service';
import { BrandMark } from './shared/brand-mark/brand-mark';
import { DisclaimerBanner } from './shared/disclaimer-banner/disclaimer-banner';
import { SiteFooter } from './shared/site-footer/site-footer';

@Component({
  selector: 'app-root',
  imports: [
    RouterLink,
    RouterOutlet,
    MatAnchor,
    MatButton,
    MatIcon,
    MatIconButton,
    MatToolbar,
    BrandMark,
    DisclaimerBanner,
    SiteFooter,
  ],
  templateUrl: './app.html',
  styleUrl: './app.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class App {
  protected readonly theme = inject(ThemeService);
  protected readonly auth = inject(AuthService);
  private readonly me = inject(MeApi);

  /** From the Api (`roles` claim of the token); shown as text, never by colour alone. */
  protected readonly isCatalogAdmin = computed(() => this.me.current()?.isCatalogAdmin === true);

  /**
   * The theme a click switches to: its icon and label are on the button. A native `title`, not MatTooltip: the
   * tooltip put the CDK overlay into the shell, and every lazy page sharing overlay code with it into the initial
   * bundle (VA-R-019, Brief #13).
   */
  private readonly target = computed(() => (this.theme.effective() === 'dark' ? 'light' : 'dark'));

  protected readonly themeIcon = computed(() => `${this.target()}_mode`);

  protected readonly themeLabel = computed(() => `Switch to ${this.target()} theme`);
}
