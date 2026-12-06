import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { copyrightYears } from './copyright-years';

export const REPOSITORY_URL = 'https://github.com/marco-soria/vestalign';
export const LICENSE_URL = `${REPOSITORY_URL}/blob/main/LICENSE`;

/** Credits, the source and the methodology link on every page. */
@Component({
  selector: 'app-site-footer',
  imports: [RouterLink],
  templateUrl: './site-footer.html',
  styleUrl: './site-footer.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SiteFooter {
  /** Computed once at startup from the browser clock. */
  protected readonly years = copyrightYears(new Date().getFullYear());
  protected readonly licenseUrl = LICENSE_URL;
  protected readonly repositoryUrl = REPOSITORY_URL;
}
