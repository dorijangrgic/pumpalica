import { ChangeDetectionStrategy, Component, OnInit, inject, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { errorMessage } from '../../core/api/errors';
import { AuthService } from '../../core/auth/auth.service';
import { Icon } from '../../shared/icon';
import { Spinner } from '../../shared/spinner';

/** Opened from the confirmation e-mail: /potvrda-emaila?token=… */
@Component({
  selector: 'app-confirm-email',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, Icon, Spinner],
  template: `
    <main class="page-plain flex flex-col items-center gap-4 pt-24 text-center">
      @switch (state()) {
        @case ('busy') {
          <app-spinner />
        }
        @case ('done') {
          <div
            class="flex size-[88px] items-center justify-center rounded-full bg-pass-soft text-pass"
          >
            <app-icon name="check" [size]="44" />
          </div>
          <h1 class="text-[26px] font-bold tracking-[-0.02em]">E-mail je potvrđen</h1>
          <p class="text-[15px] text-muted">Sad možeš slati videe i skupljati bodove.</p>
          <a
            [routerLink]="auth.isLoggedIn() ? '/danas' : '/prijava'"
            class="btn-primary mt-4 w-full"
            >Dalje</a
          >
        }
        @case ('error') {
          <h1 class="text-[26px] font-bold tracking-[-0.02em]">Potvrda nije uspjela</h1>
          <p class="error-box">{{ error() }}</p>
          <a
            [routerLink]="auth.isLoggedIn() ? '/profil' : '/prijava'"
            class="btn-secondary mt-4 w-full"
          >
            {{ auth.isLoggedIn() ? 'Pošalji novi link iz profila' : 'Prijavi se' }}
          </a>
        }
      }
    </main>
  `,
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
