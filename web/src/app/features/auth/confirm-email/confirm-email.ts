import { ChangeDetectionStrategy, Component, OnInit, inject, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { errorMessage } from '@core/api/errors';
import { AuthService } from '@core/auth/auth.service';
import { Alert } from '@shared/ui/alert/alert';
import { Spinner } from '@shared/ui/spinner/spinner';
import { StatusBadge } from '@shared/ui/status-badge/status-badge';

/** Opened from the confirmation e-mail: /potvrda-emaila?token=… */
@Component({
  selector: 'app-confirm-email',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Alert, RouterLink, Spinner, StatusBadge],
  templateUrl: './confirm-email.html',
})
export class ConfirmEmail implements OnInit {
  protected readonly auth = inject(AuthService);

  readonly token = input<string>();
  protected readonly state = signal<'busy' | 'done' | 'error'>('busy');
  protected readonly error = signal('');

  async ngOnInit(): Promise<void> {
    const token = this.token();
    if (!token) {
      this.error.set('Link nije potpun. Otvori ga ponovo iz e-maila.');
      this.state.set('error');
      return;
    }
    try {
      await this.auth.confirmEmail(token);
      this.state.set('done');
    } catch (e) {
      this.error.set(errorMessage(e));
      this.state.set('error');
    }
  }
}
