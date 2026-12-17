import { ChangeDetectionStrategy, Component, inject, input, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { errorMessage, errorStatus } from '@core/api/errors';
import { AuthService } from '@core/auth/auth.service';
import { Alert } from '@shared/ui/alert/alert';
import { AuthHeading } from '@shared/ui/auth-heading/auth-heading';
import { FormField } from '@shared/ui/form-field/form-field';
import { SubmitButton } from '@shared/ui/submit-button/submit-button';
import { safeReturnUrl } from '../return-url';

@Component({
  selector: 'app-login',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Alert, AuthHeading, FormField, FormsModule, RouterLink, SubmitButton],
  templateUrl: './login.html',
})
export class Login {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  /** Where to go after signing in (query param ?povratak=). */
  readonly povratak = input<string>();

  protected login = '';
  protected password = '';
  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);

  protected async submit(): Promise<void> {
    this.busy.set(true);
    this.error.set(null);
    try {
      await this.auth.login({ login: this.login.trim(), password: this.password });
      await this.router.navigateByUrl(safeReturnUrl(this.povratak()));
    } catch (e) {
      this.error.set(
        errorStatus(e) === 401 ? 'Pogrešno korisničko ime, e-mail ili lozinka.' : errorMessage(e),
      );
    } finally {
      this.busy.set(false);
    }
  }
}
