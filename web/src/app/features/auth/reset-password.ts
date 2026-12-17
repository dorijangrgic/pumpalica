import { ChangeDetectionStrategy, Component, inject, input, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { errorMessage } from '../../core/api/errors';
import { AuthService } from '../../core/auth/auth.service';

/** Opened from the password reset e-mail: /nova-lozinka?token=… */
@Component({
  selector: 'app-reset-password',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormsModule, RouterLink],
  template: `
    <main class="page-plain flex flex-col gap-6">
      <div class="title text-brand">Pumpalica</div>
      <h1 class="text-[30px] leading-tight font-bold tracking-[-0.02em]">Postavi novu lozinku</h1>
      @if (done()) {
        <p class="card p-5 text-[15px] text-ink-2">
          Lozinka je promijenjena. Sada se možeš prijaviti.
        </p>
        <a routerLink="/prijava" class="btn-primary">Prijavi se</a>
      } @else if (!token()) {
        <p class="error-box">Link nije potpun. Otvori ga ponovo iz e-maila.</p>
      } @else {
        <form class="flex flex-col gap-3.5" (ngSubmit)="submit()">
          <label class="field"
            >Nova lozinka
            <input
              class="input"
              type="password"
              name="password"
              autocomplete="new-password"
              minlength="8"
              required
              [(ngModel)]="password"
            />
            <span class="text-xs font-medium text-muted">Barem 8 znakova.</span>
          </label>
          @if (error()) {
            <p class="error-box" role="alert">{{ error() }}</p>
          }
          <button class="btn-primary mt-2" type="submit" [disabled]="busy()">Spremi lozinku</button>
        </form>
      }
    </main>
  `,
})
export class ResetPassword {
  private readonly auth = inject(AuthService);

  readonly token = input<string>();
  protected password = '';
  protected readonly busy = signal(false);
  protected readonly done = signal(false);
  protected readonly error = signal<string | null>(null);

  protected async submit(): Promise<void> {
    this.busy.set(true);
    this.error.set(null);
    try {
      await this.auth.resetPassword(this.token()!, this.password);
      this.done.set(true);
    } catch (e) {
      this.error.set(errorMessage(e));
    } finally {
      this.busy.set(false);
    }
  }
}
