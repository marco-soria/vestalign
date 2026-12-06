import { ChangeDetectionStrategy, Component } from '@angular/core';
import { MatAnchor } from '@angular/material/button';
import { RouterLink } from '@angular/router';

/** Where `provisionedGuard` sends a signed-in user whose account could not be loaded. */
@Component({
  selector: 'app-error-page',
  imports: [MatAnchor, RouterLink],
  template: `
    <section aria-labelledby="error-title">
      <h2 id="error-title">We could not load your account</h2>
      <p role="alert">Something went wrong. Please try again.</p>
      <a matButton="filled" routerLink="/">Try again</a>
    </section>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export default class ErrorPage {}
