import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  signal,
} from '@angular/core';
import { RouterLink } from '@angular/router';
import { ApiService } from '../../core/api/api.service';
import { errorMessage } from '../../core/api/errors';
import {
  Leaderboard as LeaderboardData,
  LeaderboardPeriod,
  WeekSummary,
} from '../../core/api/models';
import { AuthService } from '../../core/auth/auth.service';
import { CurrentGroupService } from '../../core/group/current-group.service';
import { dayMonth, points } from '../../core/format';
import { AppHeader } from '../../shared/app-header';
import { Avatar } from '../../shared/avatar';
import { Icon } from '../../shared/icon';
import { Spinner } from '../../shared/spinner';

const TABS: { period: LeaderboardPeriod; label: string }[] = [
  { period: 'Week', label: 'Tjedan' },
  { period: 'Month', label: 'Mjesec' },
  { period: 'AllTime', label: 'Ukupno' },
];

@Component({
  selector: 'app-leaderboard',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [AppHeader, Avatar, Icon, RouterLink, Spinner],
  template: `
    <main class="page">
      <app-header subtitle="Poredak" />

      <div
        class="grid grid-cols-3 gap-1 rounded-[14px] bg-line p-1"
        role="tablist"
        aria-label="Razdoblje"
      >
        @for (tab of tabs; track tab.period) {
          <button
            type="button"
            role="tab"
            [attr.aria-selected]="period() === tab.period"
            class="h-10 rounded-[11px] text-sm font-semibold"
            [class]="period() === tab.period ? 'bg-card text-ink shadow-sm' : 'text-muted'"
            (click)="period.set(tab.period)"
          >
            {{ tab.label }}
          </button>
        }
      </div>

      <p class="mt-3.5 mb-2 text-[13px] text-muted">{{ rangeLabel() }}</p>

      @if (loading()) {
        <app-spinner />
      } @else if (error()) {
        <p class="error-box" role="alert">{{ error() }}</p>
      } @else if (board(); as b) {
        @if (b.entries.length === 0) {
          <p class="card p-5 text-[15px] text-muted">Još nema bodova u ovom razdoblju.</p>
        }
        <ol class="flex flex-col gap-2">
          @for (e of b.entries; track e.userId) {
            <li
              class="flex items-center gap-3 rounded-2xl border border-line px-4 py-3"
              [class]="e.userId === myId() ? 'bg-brand-soft' : 'bg-card'"
            >
              <span
                class="w-[22px] text-lg font-bold tracking-[-0.02em]"
                [class]="e.rank === 1 ? 'text-brand' : 'text-muted'"
                >{{ e.rank }}</span
              >
              <app-avatar [userId]="e.userId" [name]="e.nickname" [size]="40" />
              <div class="min-w-0 flex-1">
                <div class="truncate text-base font-semibold">
                  {{ e.userId === myId() ? 'Ti' : e.nickname }}
                </div>
                <div class="flex items-center gap-2 text-xs text-muted">
                  @if (e.streak > 0) {
                    <span class="flex items-center gap-1 text-brand-dark"
                      ><app-icon name="flame" [size]="13" /> {{ e.streak }} zaredom</span
                    >
                  }
                  @if (e.weeksWon > 0) {
                    <span class="flex items-center gap-1"
                      ><app-icon name="trophy" [size]="13" /> {{ e.weeksWon }}</span
                    >
                  }
                </div>
              </div>
              <span
                class="text-[22px] font-bold tracking-[-0.02em]"
                [attr.aria-label]="pointsLabel(e.points)"
                >{{ e.points }}</span
              >
            </li>
          }
        </ol>
      }

      @if (lastFinished(); as w) {
        <a
          [routerLink]="['/tjedan', w.id, 'rezultati']"
          class="mt-4 block text-center text-sm font-semibold"
          >Rezultati prošlog tjedna →</a
        >
      }
    </main>
  `,
})
export class Leaderboard {
  private readonly api = inject(ApiService);
  private readonly auth = inject(AuthService);
  private readonly groups = inject(CurrentGroupService);

  protected readonly tabs = TABS;
  protected readonly period = signal<LeaderboardPeriod>('Week');
  protected readonly loading = signal(true);
  protected readonly error = signal<string | null>(null);
  protected readonly board = signal<LeaderboardData | null>(null);
  protected readonly lastFinished = signal<WeekSummary | null>(null);
  protected readonly myId = computed(() => this.auth.profile()?.id);

  protected readonly rangeLabel = computed(() => {
    const b = this.board();
    if (!b || !b.from || !b.to) {
      return 'Svi bodovi od početka';
    }
    const tz = this.groups.current()?.timeZone ?? this.auth.timeZone();
    return `${dayMonth(b.from, tz)} – ${dayMonth(new Date(Date.parse(b.to) - 1), tz)}`;
  });

  constructor() {
    effect(() => {
      const groupId = this.groups.currentId();
      const period = this.period();
      if (groupId !== null) {
        void this.load(groupId, period);
      }
    });
    effect(() => {
      const groupId = this.groups.currentId();
      if (groupId !== null) {
        void this.loadLastFinished(groupId);
      }
    });
  }

  protected pointsLabel(n: number): string {
    return points(n);
  }

  private async load(groupId: number, period: LeaderboardPeriod): Promise<void> {
    this.loading.set(true);
    this.error.set(null);
    try {
      this.board.set(await this.api.getLeaderboard(groupId, period));
    } catch (e) {
      this.error.set(errorMessage(e));
    } finally {
      this.loading.set(false);
    }
  }

  private async loadLastFinished(groupId: number): Promise<void> {
    try {
      const weeks = await this.api.getWeeks(groupId);
      this.lastFinished.set(
        weeks
          .filter((w) => w.status === 'Finished')
          .sort((a, b) => Date.parse(b.startsAt) - Date.parse(a.startsAt))[0] ?? null,
      );
    } catch {
      this.lastFinished.set(null);
    }
  }
}
