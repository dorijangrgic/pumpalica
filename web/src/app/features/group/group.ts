import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  signal,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { ApiService } from '../../core/api/api.service';
import { errorMessage } from '../../core/api/errors';
import {
  GroupDetails,
  GroupMember,
  Invitation,
  WeekDetails,
  WeekSummary,
} from '../../core/api/models';
import { AuthService } from '../../core/auth/auth.service';
import { CurrentGroupService } from '../../core/group/current-group.service';
import { challengeLabel, dayMonth, pluralHr, weekRange, weekdayShort } from '../../core/format';
import { AppHeader } from '../../shared/app-header';
import { Avatar } from '../../shared/avatar';
import { Icon } from '../../shared/icon';
import { Spinner } from '../../shared/spinner';

@Component({
  selector: 'app-group',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [AppHeader, Avatar, FormsModule, Icon, RouterLink, Spinner],
  template: `
    <main class="page">
      <app-header [subtitle]="membersLabel()" />

      @if (loading() && !details()) {
        <app-spinner />
      } @else if (details(); as g) {
        @if (activeWeek(); as w) {
          <section class="card flex flex-col gap-3 px-5 py-[18px]">
            <div class="flex items-center justify-between">
              <span class="eyebrow text-pass">Aktivan tjedan</span>
              <span class="text-[13px] text-muted">plan: {{ w.createdBy }}</span>
            </div>
            <ul class="flex flex-wrap gap-1.5 text-[13px]">
              @for (c of w.days; track c.id) {
                <li
                  class="rounded-lg px-2.5 py-1.5"
                  [class]="
                    isToday(c.startsAt, c.endsAt)
                      ? 'bg-brand-soft font-semibold text-brand-ink'
                      : 'bg-chip'
                  "
                >
                  {{ dayLabel(c.startsAt) }} {{ label(c) }}
                </li>
              }
            </ul>
            <a [routerLink]="['/tjedan', w.id, 'rezultati']" class="text-sm font-semibold"
              >Trenutni poredak tjedna →</a
            >
          </section>
        }

        <section class="card mt-3 flex items-center justify-between gap-3 px-5 py-4">
          @if (upcoming(); as w) {
            <div class="min-w-0">
              <div class="text-[13px] text-muted">
                Sljedeći tjedan · {{ w.status === 'Draft' ? 'nacrt' : 'objavljen' }}
              </div>
              <div class="text-[15px] font-semibold">{{ range(w) }} · {{ w.createdBy }}</div>
            </div>
            @if (w.createdById === auth.profile()?.id) {
              <a [routerLink]="['/plan', w.id]" class="btn-dark shrink-0">Uredi</a>
            }
          } @else {
            <div>
              <div class="text-[13px] text-muted">Sljedeći tjedan</div>
              <div class="text-[15px] font-semibold">Još nije isplaniran</div>
            </div>
            <a routerLink="/plan" class="btn-dark shrink-0">Isplaniraj</a>
          }
        </section>

        <div class="mt-5 flex items-center justify-between">
          <h2 class="text-lg font-bold tracking-[-0.02em]">Članovi</h2>
          <span class="text-[13px] text-muted">{{ g.members.length }} / 20</span>
        </div>
        <ul class="mt-1">
          @for (m of g.members; track m.userId) {
            <li class="flex items-center gap-3 py-2.5">
              <app-avatar [userId]="m.userId" [name]="m.username" [size]="36" />
              <span class="flex-1 text-[15px] font-medium">{{
                m.userId === auth.profile()?.id ? 'Ti' : m.username
              }}</span>
              @if (m.role === 'Admin') {
                <span class="rounded-md bg-chip px-2 py-0.5 text-xs font-semibold text-muted"
                  >admin</span
                >
              }
              @if (g.myRole === 'Admin' && m.userId !== auth.profile()?.id) {
                <button
                  type="button"
                  class="flex size-9 items-center justify-center rounded-full text-muted hover:bg-chip hover:text-fail"
                  [attr.aria-label]="'Izbaci ' + m.username"
                  (click)="remove(g, m)"
                >
                  <app-icon name="x" [size]="18" />
                </button>
              }
            </li>
          }
        </ul>

        <form class="mt-3 flex flex-col gap-2.5" (ngSubmit)="invite(g)">
          <label class="field"
            >Dodaj korisničkim imenom ili pozovi e-mailom
            <input
              class="input"
              type="text"
              name="inviteEmail"
              placeholder="ivana ili prijatelj@primjer.hr"
              autocomplete="off"
              autocapitalize="none"
              spellcheck="false"
              required
              [(ngModel)]="inviteEmail"
            />
          </label>
          <button type="submit" class="btn-outline" [disabled]="inviting() || !inviteEmail.trim()">
            @if (inviteEmail.includes('@')) {
              <app-icon name="mail" [size]="20" /> Pošalji pozivnicu
            } @else {
              <app-icon name="plus" [size]="20" /> Dodaj u grupu
            }
          </button>
          @if (inviteNote()) {
            <p class="text-sm font-medium text-pass" role="status">{{ inviteNote() }}</p>
          }
        </form>

        @if (invitations().length > 0) {
          <h3 class="mt-5 text-sm font-semibold text-muted">Poslane pozivnice</h3>
          <ul class="mt-1 text-sm">
            @for (i of invitations(); track i.id) {
              <li class="flex justify-between border-b border-line py-2.5">
                <span class="truncate">{{ i.email }}</span>
                <span class="shrink-0 text-muted">vrijedi do {{ expiry(i) }}</span>
              </li>
            }
          </ul>
        }

        @if (error()) {
          <p class="error-box mt-4" role="alert">{{ error() }}</p>
        }

        @if (g.myRole === 'Admin') {
          <h2 class="mt-8 text-lg font-bold tracking-[-0.02em]">Postavke grupe</h2>
          <form class="mt-2 flex flex-col gap-2.5" (ngSubmit)="rename(g)">
            <label class="field"
              >Ime grupe
              <input
                class="input"
                type="text"
                name="groupName"
                maxlength="60"
                autocomplete="off"
                required
                [(ngModel)]="groupName"
              />
            </label>
            <button
              type="submit"
              class="btn-outline"
              [disabled]="saving() || !groupName.trim() || groupName.trim() === g.name"
            >
              <app-icon name="pencil" [size]="18" /> Spremi ime
            </button>
            @if (renameNote()) {
              <p class="text-sm font-medium text-pass" role="status">{{ renameNote() }}</p>
            }
          </form>
          <button
            type="button"
            class="mt-4 flex w-full items-center justify-center gap-2 rounded-xl border border-fail/40 py-3 text-sm font-semibold text-fail hover:bg-fail-soft"
            [disabled]="saving()"
            (click)="deleteGroup(g)"
          >
            <app-icon name="trash" [size]="18" /> Obriši grupu
          </button>
        }

        <button
          type="button"
          class="mt-8 w-full py-3 text-sm font-semibold text-fail"
          (click)="leave(g)"
        >
          Napusti grupu
        </button>
      } @else if (error()) {
        <p class="error-box" role="alert">{{ error() }}</p>
      }
    </main>
  `,
})
export class Group {
  protected readonly auth = inject(AuthService);
  private readonly api = inject(ApiService);
  private readonly groups = inject(CurrentGroupService);
  private readonly router = inject(Router);

  protected readonly loading = signal(true);
  protected readonly error = signal<string | null>(null);
  protected readonly details = signal<GroupDetails | null>(null);
  protected readonly activeWeek = signal<WeekDetails | null>(null);
  protected readonly upcoming = signal<WeekSummary | null>(null);
  protected readonly invitations = signal<Invitation[]>([]);
  protected readonly inviting = signal(false);
  protected readonly inviteNote = signal<string | null>(null);
  protected readonly saving = signal(false);
  protected readonly renameNote = signal<string | null>(null);
  protected inviteEmail = '';
  protected groupName = '';

  private readonly tz = computed(() => this.groups.current()?.timeZone ?? this.auth.timeZone());

  protected readonly membersLabel = computed(() => {
    const n = this.details()?.members.length ?? this.groups.current()?.memberCount ?? 0;
    return `${n} ${pluralHr(n, 'član', 'člana', 'članova')}`;
  });

  constructor() {
    effect(() => {
      const groupId = this.groups.currentId();
      if (groupId !== null) {
        void this.load(groupId);
      }
    });
  }

  protected dayLabel(iso: string): string {
    return weekdayShort(iso, this.tz());
  }

  protected label = challengeLabel;

  protected isToday(startsAt: string, endsAt: string): boolean {
    const now = Date.now();
    return Date.parse(startsAt) <= now && now < Date.parse(endsAt);
  }

  protected range(w: WeekSummary): string {
    return weekRange(w.startsAt, w.endsAt, this.tz());
  }

  protected expiry(i: Invitation): string {
    return dayMonth(i.expiresAt, this.auth.timeZone());
  }

  protected async invite(g: GroupDetails): Promise<void> {
    const email = this.inviteEmail.trim();
    if (!email) {
      return;
    }
    this.inviting.set(true);
    this.error.set(null);
    this.inviteNote.set(null);
    try {
      if (email.includes('@')) {
        await this.api.invite(g.id, email);
        this.inviteEmail = '';
        this.inviteNote.set(`Pozivnica je poslana na ${email}.`);
        this.invitations.set(await this.api.getPendingInvitations(g.id));
      } else {
        this.details.set(await this.api.addMembers(g.id, [email]));
        this.inviteEmail = '';
        this.inviteNote.set(`${email} je dodan/a u grupu.`);
      }
    } catch (e) {
      this.error.set(errorMessage(e));
    } finally {
      this.inviting.set(false);
    }
  }

  protected async remove(g: GroupDetails, m: GroupMember): Promise<void> {
    if (!confirm(`Izbaciti ${m.username} iz grupe?`)) {
      return;
    }
    try {
      await this.api.removeMember(g.id, m.userId);
      await this.load(g.id);
    } catch (e) {
      this.error.set(errorMessage(e));
    }
  }

  protected async rename(g: GroupDetails): Promise<void> {
    const name = this.groupName.trim();
    if (!name || name === g.name) {
      return;
    }
    this.saving.set(true);
    this.error.set(null);
    this.renameNote.set(null);
    try {
      const updated = await this.api.updateGroup(g.id, { name });
      this.details.set(updated);
      this.groupName = updated.name;
      this.renameNote.set('Ime grupe je spremljeno.');
      await this.groups.reload();
    } catch (e) {
      this.error.set(errorMessage(e));
    } finally {
      this.saving.set(false);
    }
  }

  protected async deleteGroup(g: GroupDetails): Promise<void> {
    if (
      !confirm(
        `Obrisati grupu ${g.name}? Brišu se svi tjedni, videi, glasovi i bodovi grupe. Ovo se ne može vratiti.`,
      )
    ) {
      return;
    }
    this.saving.set(true);
    this.error.set(null);
    try {
      await this.api.deleteGroup(g.id);
      await this.groups.reload();
      await this.router.navigateByUrl(this.groups.current() ? '/danas' : '/dobrodosli');
    } catch (e) {
      this.error.set(errorMessage(e));
    } finally {
      this.saving.set(false);
    }
  }

  protected async leave(g: GroupDetails): Promise<void> {
    if (
      !confirm(`Napustiti grupu ${g.name}? Bodovi ostaju zapisani, ali više nećeš vidjeti izazove.`)
    ) {
      return;
    }
    try {
      await this.api.removeMember(g.id, this.auth.profile()!.id);
      await this.groups.reload();
      await this.router.navigateByUrl(this.groups.current() ? '/danas' : '/dobrodosli');
    } catch (e) {
      this.error.set(errorMessage(e));
    }
  }

  private async load(groupId: number): Promise<void> {
    this.loading.set(true);
    this.error.set(null);
    try {
      const [details, weeks, invitations] = await Promise.all([
        this.api.getGroup(groupId),
        this.api.getWeeks(groupId),
        this.api.getPendingInvitations(groupId).catch(() => [] as Invitation[]),
      ]);
      const active = weeks.find((w) => w.status === 'Active');
      this.details.set(details);
      this.groupName = details.name;
      this.renameNote.set(null);
      this.invitations.set(invitations);
      this.activeWeek.set(active ? await this.api.getWeek(active.id) : null);
      this.upcoming.set(
        weeks
          .filter((w) => w.status === 'Scheduled' || w.status === 'Draft')
          .sort((a, b) => Date.parse(a.startsAt) - Date.parse(b.startsAt))[0] ?? null,
      );
    } catch (e) {
      this.error.set(errorMessage(e));
    } finally {
      this.loading.set(false);
    }
  }
}
