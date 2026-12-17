import { ChangeDetectionStrategy, Component, OnInit, inject, input, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { ApiService } from '../../core/api/api.service';
import { errorMessage } from '../../core/api/errors';
import { InvitationPreview } from '../../core/api/models';
import { AuthService } from '../../core/auth/auth.service';
import { CurrentGroupService } from '../../core/group/current-group.service';
import { Spinner } from '../../shared/spinner';

/**
 * Opened from the invitation e-mail: /pozivnica/:token. Shows who invites whom; a signed-in user joins
 * with one tap, anyone else registers (or signs in) first and comes back here.
 */
@Component({
  selector: 'app-invitation',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, Spinner],
  template: `
    <main class="page-plain flex flex-col gap-6">
      <div class="title text-brand">Pumpalica</div>
      @if (loading()) {
        <app-spinner />
      } @else if (preview(); as p) {
        <div class="flex items-center gap-3.5 rounded-[18px] bg-brand-soft p-4">
          <span
            class="flex size-12 shrink-0 items-center justify-center rounded-full bg-[#FDE68A] text-[19px] font-bold text-[#78350F]"
            aria-hidden="true"
            >{{ p.invitedBy[0]?.toUpperCase() }}</span
          >
          <p class="text-[15px] leading-snug text-ink-2">
            <b class="text-ink">{{ p.invitedBy }}</b> te poziva u grupu
            <b class="text-ink">{{ p.groupName }}</b>
          </p>
        </div>

        @if (auth.isLoggedIn()) {
          <h1 class="text-[30px] leading-tight font-bold tracking-[-0.02em]">Uđi u grupu</h1>
          @if (error()) {
            <p class="error-box" role="alert">{{ error() }}</p>
          }
          <button type="button" class="btn-primary" [disabled]="busy()" (click)="accept()">
            Pridruži se grupi
          </button>
        } @else {
          <h1 class="text-[30px] leading-tight font-bold tracking-[-0.02em]">
            {{ p.hasAccount ? 'Prijavi se i uđi u grupu' : 'Napravi račun i uđi u grupu' }}
          </h1>
          @if (p.hasAccount) {
            <a routerLink="/prijava" [queryParams]="{ povratak: here }" class="btn-primary"
              >Prijavi se</a
            >
          } @else {
            <a
              routerLink="/registracija"
              [queryParams]="{ povratak: here, email: p.email }"
              class="btn-primary"
              >Napravi račun</a
            >
            <p class="text-center text-sm text-muted">
              Već imaš račun?
              <a routerLink="/prijava" [queryParams]="{ povratak: here }" class="font-semibold"
                >Prijavi se</a
              >
            </p>
          }
        }
      } @else {
        <h1 class="text-[26px] font-bold tracking-[-0.02em]">Pozivnica ne vrijedi</h1>
        <p class="error-box">{{ error() }}</p>
        <a routerLink="/danas" class="btn-secondary">Na početnu</a>
      }
    </main>
  `,
})
export class InvitationPage implements OnInit {
  protected readonly auth = inject(AuthService);
  private readonly api = inject(ApiService);
  private readonly groups = inject(CurrentGroupService);
  private readonly router = inject(Router);

  readonly token = input.required<string>();

  protected readonly loading = signal(true);
  protected readonly busy = signal(false);
  protected readonly preview = signal<InvitationPreview | null>(null);
  protected readonly error = signal<string | null>(null);

  protected get here(): string {
    return `/pozivnica/${encodeURIComponent(this.token())}`;
  }

  async ngOnInit(): Promise<void> {
    try {
      this.preview.set(await this.api.previewInvitation(this.token()));
    } catch (e) {
      this.error.set(errorMessage(e, 'Pozivnica je istekla ili ne postoji.'));
    } finally {
      this.loading.set(false);
    }
  }

  protected async accept(): Promise<void> {
    this.busy.set(true);
    this.error.set(null);
    try {
      const joined = await this.api.acceptInvitation(this.token());
      await this.groups.reload();
      this.groups.select(joined.groupId);
      // Accepting an invitation also confirms the e-mail address.
      await this.auth.loadProfile();
      await this.router.navigateByUrl('/danas');
    } catch (e) {
      this.error.set(errorMessage(e));
    } finally {
      this.busy.set(false);
    }
  }
}
