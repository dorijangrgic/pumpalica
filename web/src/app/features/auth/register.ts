import { ChangeDetectionStrategy, Component, OnInit, inject, input, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { errorMessage } from '../../core/api/errors';
import { AuthService } from '../../core/auth/auth.service';
import { safeReturnUrl } from './login';

@Component({
  selector: 'app-register',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormsModule, RouterLink],
  template: `
    <main class="page-plain flex flex-col gap-6">
      <div class="title text-brand">Pumpalica</div>
      <div>
        <h1 class="text-[30px] leading-tight font-bold tracking-[-0.02em]">Napravi račun</h1>
        <p class="mt-2 text-[15px] text-muted">Tri polja i krećeš s izazovima.</p>
      </div>

      <form class="flex flex-col gap-3.5" (ngSubmit)="submit()">
        <label class="field"
          >E-mail
          <input
            class="input"
            type="email"
            name="email"
            autocomplete="email"
            required
            [(ngModel)]="emailValue"
          />
        </label>
        <label class="field"
          >Korisničko ime
          <input
            class="input"
            type="text"
            name="username"
            autocomplete="username"
            minlength="3"
            maxlength="20"
            required
            [(ngModel)]="username"
          />
        </label>
        <label class="field"
          >Lozinka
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
        <button class="btn-primary mt-2" type="submit" [disabled]="busy()">
          {{ busy() ? 'Stvaram račun…' : 'Registriraj se' }}
        </button>
      </form>

      <p class="text-center text-sm text-muted">
        Već imaš račun?
        <a
          routerLink="/prijava"
          [queryParams]="povratak() ? { povratak: povratak() } : {}"
          class="font-semibold"
          >Prijavi se</a
        >
      </p>
    </main>
  `,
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
