import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { errorMessage } from '@core/api/errors';
import { AuthService } from '@core/auth/auth.service';
import { Alert } from '@shared/ui/alert/alert';

/** Reminds the user to confirm their e-mail (needed to send videos) and resends the link. The text is projected. */
@Component({
  selector: 'app-confirm-email-banner',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'block rounded-2xl bg-warn-soft px-4 py-3 text-sm text-warn-ink' },
  imports: [Alert],
  templateUrl: './confirm-email-banner.html',
})
export class ConfirmEmailBanner {
  private readonly auth = inject(AuthService);

  protected readonly sent = signal(false);
  protected readonly error = signal<string | null>(null);

  protected async resend(): Promise<void> {
    this.error.set(null);
    try {
      await this.auth.resendConfirmation();
      this.sent.set(true);
    } catch (e) {
      this.error.set(errorMessage(e));
    }
  }
}
