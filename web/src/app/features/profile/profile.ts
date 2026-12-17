import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ApiService } from '../../core/api/api.service';
import { errorMessage } from '../../core/api/errors';
import { AuthService } from '../../core/auth/auth.service';
import { PushService } from '../../core/push/push.service';
import { Avatar } from '../../shared/avatar';
import { Icon } from '../../shared/icon';

@Component({
  selector: 'app-profile',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Avatar, FormsModule, Icon, RouterLink],
  template: `
    <main class="page">
      <div class="flex items-center gap-3">
        <a routerLink="/danas" aria-label="Natrag" class="back-btn"
          ><app-icon name="chevronLeft" [size]="20"
        /></a>
        <h1 class="title">Profil</h1>
      </div>

      @if (auth.profile(); as me) {
        <div class="mt-6 flex items-center gap-4">
          <app-avatar [userId]="me.id" [name]="me.username" [size]="56" />
          <div class="min-w-0">
            <div class="truncate text-lg font-bold">{{ me.username }}</div>
            <div class="truncate text-sm text-muted">{{ me.email }}</div>
          </div>
        </div>

        @if (!me.emailConfirmed) {
          <div class="mt-4 rounded-2xl bg-warn-soft px-4 py-3 text-sm text-warn-ink">
            E-mail još nije potvrđen.
            <button
              type="button"
              class="ml-1 font-semibold underline"
              [disabled]="resent()"
              (click)="resend()"
            >
              {{ resent() ? 'Link poslan' : 'Pošalji link ponovo' }}
            </button>
          </div>
        }

        <form class="card mt-5 flex flex-col gap-3.5 p-5" (ngSubmit)="save()">
          <label class="field"
            >Korisničko ime
            <input
              class="input"
              type="text"
              name="username"
              minlength="3"
              maxlength="20"
              required
              [(ngModel)]="username"
            />
          </label>
          <label class="field"
            >Podsjetnik svaki dan u
            <input class="input" type="time" name="reminder" required [(ngModel)]="reminder" />
          </label>
          <label class="field"
            >Vremenska zona
            <select class="input" name="timeZone" [(ngModel)]="timeZone">
              @for (z of zones; track z) {
                <option [value]="z">{{ z }}</option>
              }
            </select>
          </label>
          @if (saved()) {
            <p class="text-sm font-medium text-pass" role="status">Spremljeno.</p>
          }
          <button type="submit" class="btn-primary h-[52px] text-base" [disabled]="busy()">
            Spremi
          </button>
        </form>

        <section class="card mt-4 flex items-center justify-between gap-3 px-5 py-4">
          <div class="flex items-center gap-3">
            <app-icon name="bell" [size]="22" class="text-muted" />
            <div>
              <div class="text-[15px] font-semibold">Obavijesti</div>
              <div class="text-[13px] text-muted">
                {{ push.available ? 'Podsjetnik, novi tjedan i videi ekipe' : 'Stižu uskoro' }}
              </div>
            </div>
          </div>
          @if (push.available) {
            <button type="button" class="btn-dark" (click)="enablePush()">Uključi</button>
          }
        </section>

        @if (error()) {
          <p class="error-box mt-4" role="alert">{{ error() }}</p>
        }

        <button type="button" class="btn-secondary mt-6 w-full" (click)="auth.logout()">
          <app-icon name="logout" [size]="20" /> Odjavi se
        </button>
      }
    </main>
  `,
})
export class Profile implements OnInit {
  protected readonly auth = inject(AuthService);
  protected readonly push = inject(PushService);
  private readonly api = inject(ApiService);

  protected zones = Intl.supportedValuesOf('timeZone');
  protected username = '';
  protected reminder = '08:00';
  protected timeZone = '';
  protected readonly busy = signal(false);
  protected readonly saved = signal(false);
  protected readonly resent = signal(false);
  protected readonly error = signal<string | null>(null);

  ngOnInit(): void {
    const me = this.auth.profile();
    if (me) {
      this.username = me.username;
      this.reminder = me.reminderTime.slice(0, 5);
      this.timeZone = me.timeZone;
      if (!this.zones.includes(me.timeZone)) {
        this.zones = [me.timeZone, ...this.zones];
      }
    }
  }

  protected async save(): Promise<void> {
    this.busy.set(true);
    this.saved.set(false);
    this.error.set(null);
    try {
      const timeZoneChanged = this.timeZone !== this.auth.profile()?.timeZone;
      this.auth.profile.set(
        await this.api.updateProfile({
          username: this.username.trim(),
          reminderTime: `${this.reminder}:00`,
          timeZone: this.timeZone,
        }),
      );
      if (timeZoneChanged) {
        // The API reads the zone from the access token, so take a fresh one right away.
        await this.auth.refresh();
      }
      this.saved.set(true);
    } catch (e) {
      this.error.set(errorMessage(e));
    } finally {
      this.busy.set(false);
    }
  }

  protected async resend(): Promise<void> {
    try {
      await this.auth.resendConfirmation();
      this.resent.set(true);
    } catch (e) {
      this.error.set(errorMessage(e));
    }
  }

  protected async enablePush(): Promise<void> {
    try {
      await this.push.enable();
    } catch (e) {
      this.error.set(errorMessage(e, 'Obavijesti nisu uključene. Provjeri dozvole u pregledniku.'));
    }
  }
}
