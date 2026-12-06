import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { MatIconButton } from '@angular/material/button';
import { MatIcon } from '@angular/material/icon';
import { MatToolbar } from '@angular/material/toolbar';
import { MatTooltip } from '@angular/material/tooltip';
import { RouterLink, RouterOutlet } from '@angular/router';
import { ThemeService } from './core/theme/theme.service';
import { BrandMark } from './shared/brand-mark/brand-mark';
import { DisclaimerBanner } from './shared/disclaimer-banner/disclaimer-banner';
import { SiteFooter } from './shared/site-footer/site-footer';

@Component({
  selector: 'app-root',
  imports: [
    RouterLink,
    RouterOutlet,
    MatIcon,
    MatIconButton,
    MatToolbar,
    MatTooltip,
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

  /** The theme a click switches to: its icon and label are on the button. */
  private readonly target = computed(() => (this.theme.effective() === 'dark' ? 'light' : 'dark'));

  protected readonly themeIcon = computed(() => `${this.target()}_mode`);

  protected readonly themeLabel = computed(() => `Switch to ${this.target()} theme`);
}
