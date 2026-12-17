import { ChangeDetectionStrategy, Component, OnInit, inject, input, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { errorMessage } from '@core/api/errors';
import { AuthService } from '@core/auth/auth.service';
import { Alert } from '@shared/ui/alert/alert';
import { AuthHeading } from '@shared/ui/auth-heading/auth-heading';
import { FormField } from '@shared/ui/form-field/form-field';
import { SubmitButton } from '@shared/ui/submit-button/submit-button';
import { safeReturnUrl } from '../return-url';

@Component({
  selector: 'app-register',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Alert, AuthHeading, FormField, FormsModule, RouterLink, SubmitButton],
  templateUrl: './register.html',
})
export class Register implements OnInit {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  readonly povratak = input<string>();
  /** Pre-filled from an invitation link. */
  readonly email = input<string>('');

  protected emailValue = '';
  protected username = '';
  protected password = '';
  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);

  ngOnInit(): void {
    this.emailValue = this.email() ?? '';
  }

  protected async submit(): Promise<void> {
    this.busy.set(true);
    this.error.set(null);
    try {
      await this.auth.register({
        email: this.emailValue.trim(),
        username: this.username.trim(),
        password: this.password,
      });
      await this.router.navigateByUrl(safeReturnUrl(this.povratak()));
    } catch (e) {
      this.error.set(errorMessage(e));
    } finally {
      this.busy.set(false);
    }
  }
}
