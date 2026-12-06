import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { MatIconButton } from '@angular/material/button';
import { MatIcon } from '@angular/material/icon';
import { MatToolbar } from '@angular/material/toolbar';
import { MatTooltip } from '@angular/material/tooltip';
import { RouterLink, RouterOutlet } from '@angular/router';
import { THEME_ORDER, ThemeMode, ThemeService } from './core/theme/theme.service';
import { BrandMark } from './shared/brand-mark/brand-mark';
import { DisclaimerBanner } from './shared/disclaimer-banner/disclaimer-banner';
import { SiteFooter } from './shared/site-footer/site-footer';

const LABELS: Record<ThemeMode, string> = { system: 'system', light: 'light', dark: 'dark' };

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

  /** The icon of the current mode. */
  protected readonly themeIcon = computed(() => `${this.theme.mode()}_mode`);

  protected readonly themeLabel = computed(() => {
    const mode = this.theme.mode();
    const next = THEME_ORDER[(THEME_ORDER.indexOf(mode) + 1) % THEME_ORDER.length];
    return `Theme: ${LABELS[mode]}. Switch to ${LABELS[next]} theme`;
  });
}
