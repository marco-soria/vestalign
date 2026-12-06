import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { MatAnchor } from '@angular/material/button';
import { RouterLink } from '@angular/router';
import { AssessmentsApi } from '../../core/api/assessments-api';
import { HealthApi } from '../../core/api/health-api';
import { AuthService } from '../../core/auth/auth.service';
import { levelName } from '../../core/suitability/reason-text';

@Component({
  selector: 'app-home',
  imports: [MatAnchor, RouterLink],
  templateUrl: './home.html',
  styleUrl: './home.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Home {
  private readonly auth = inject(AuthService);

  protected readonly alive = inject(HealthApi).alive();
  /** Signed in only; a 404 `Assessment.NoneCompleted` simply shows nothing. */
  protected readonly current = inject(AssessmentsApi).current(() => this.auth.isAuthenticated());
  protected readonly levelName = levelName;
}
