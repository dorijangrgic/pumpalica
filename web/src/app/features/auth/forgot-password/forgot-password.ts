import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { errorMessage } from '@core/api/errors';
import { AuthService } from '@core/auth/auth.service';
import { Alert } from '@shared/ui/alert/alert';
import { AuthHeading } from '@shared/ui/auth-heading/auth-heading';
import { FormField } from '@shared/ui/form-field/form-field';
import { SubmitButton } from '@shared/ui/submit-button/submit-button';

@Component({
  selector: 'app-forgot-password',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Alert, AuthHeading, FormField, FormsModule, RouterLink, SubmitButton],
  templateUrl: './forgot-password.html',
})
export class ForgotPassword {
  private readonly auth = inject(AuthService);

  protected email = '';
  protected readonly busy = signal(false);
  protected readonly sent = signal(false);
  protected readonly error = signal<string | null>(null);

  protected async submit(): Promise<void> {
    this.busy.set(true);
    this.error.set(null);
    try {
      await this.auth.forgotPassword(this.email.trim());
      this.sent.set(true);
    } catch (e) {
      this.error.set(errorMessage(e));
    } finally {
      this.busy.set(false);
    }
  }
}
