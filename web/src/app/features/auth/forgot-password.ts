import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { errorMessage } from '../../core/api/errors';
import { AuthService } from '../../core/auth/auth.service';

@Component({
  selector: 'app-forgot-password',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormsModule, RouterLink],
  template: `
    <main class="page-plain flex flex-col gap-6">
      <div class="title text-brand">Pumpalica</div>
      <h1 class="text-[30px] leading-tight font-bold tracking-[-0.02em]">Nova lozinka</h1>
      @if (sent()) {
        <p class="card p-5 text-[15px] leading-relaxed text-ink-2">
          Ako postoji račun s adresom <b class="text-ink">{{ email }}</b>, poslali smo link za novu
          lozinku. Link vrijedi sat vremena.
        </p>
      } @else {
        <p class="text-[15px] text-muted">Upiši e-mail i poslat ćemo ti link za novu lozinku.</p>
        <form class="flex flex-col gap-3.5" (ngSubmit)="submit()">
          <label class="field"
            >E-mail
            <input
              class="input"
              type="email"
              name="email"
              autocomplete="email"
              required
              [(ngModel)]="email"
            />
          </label>
          @if (error()) {
            <p class="error-box" role="alert">{{ error() }}</p>
          }
          <button class="btn-primary mt-2" type="submit" [disabled]="busy()">Pošalji link</button>
        </form>
      }
      <a routerLink="/prijava" class="text-center text-sm font-semibold">Natrag na prijavu</a>
    </main>
  `,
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
