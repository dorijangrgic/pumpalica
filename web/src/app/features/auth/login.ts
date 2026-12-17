import { ChangeDetectionStrategy, Component, inject, input, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { errorMessage, errorStatus } from '../../core/api/errors';
import { AuthService } from '../../core/auth/auth.service';

@Component({
  selector: 'app-login',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormsModule, RouterLink],
  template: `
    <main class="page-plain flex flex-col gap-6">
      <div class="title text-brand">Pumpalica</div>
      <div>
        <h1 class="text-[30px] leading-tight font-bold tracking-[-0.02em]">Bok opet!</h1>
        <p class="mt-2 text-[15px] text-muted">Prijavi se i nastavi s izazovima.</p>
      </div>

      <form class="flex flex-col gap-3.5" (ngSubmit)="submit()">
        <label class="field"
          >Korisničko ime ili e-mail
          <input
            class="input"
            type="text"
            name="login"
            autocomplete="username"
            autocapitalize="none"
            spellcheck="false"
            required
            [(ngModel)]="login"
          />
        </label>
        <label class="field"
          >Lozinka
          <input
            class="input"
            type="password"
            name="password"
            autocomplete="current-password"
            required
            [(ngModel)]="password"
          />
        </label>
        @if (error()) {
          <p class="error-box" role="alert">{{ error() }}</p>
        }
        <button class="btn-primary mt-2" type="submit" [disabled]="busy()">
          {{ busy() ? 'Prijava…' : 'Prijavi se' }}
        </button>
      </form>

      <a routerLink="/zaboravljena-lozinka" class="text-center text-sm font-semibold"
        >Zaboravio/la si lozinku?</a
      >
      <p class="text-center text-sm text-muted">
        Nemaš račun?
        <a
          routerLink="/registracija"
          [queryParams]="povratak() ? { povratak: povratak() } : {}"
          class="font-semibold"
          >Registriraj se</a
        >
      </p>
    </main>
  `,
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

/** Only in-app paths, so a crafted link cannot send the user elsewhere after login. */
export function safeReturnUrl(url: string | undefined): string {
  return url && url.startsWith('/') && !url.startsWith('//') ? url : '/danas';
}
