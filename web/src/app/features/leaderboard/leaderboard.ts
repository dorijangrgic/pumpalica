import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  signal,
} from '@angular/core';
import { RouterLink } from '@angular/router';
import { ApiService } from '@core/api/api.service';
import { errorMessage } from '@core/api/errors';
import { Leaderboard as LeaderboardData, LeaderboardPeriod, WeekSummary } from '@core/api/models';
import { AuthService } from '@core/auth/auth.service';
import { dayMonth } from '@core/format';
import { CurrentGroupService } from '@core/group/current-group.service';
import { AppHeader } from '@shared/layout/app-header/app-header';
import { Alert } from '@shared/ui/alert/alert';
import { SegmentOption, SegmentedControl } from '@shared/ui/segmented-control/segmented-control';
import { Spinner } from '@shared/ui/spinner/spinner';
import { LeaderboardRow } from './leaderboard-row/leaderboard-row';

const TABS: SegmentOption<LeaderboardPeriod>[] = [
  { value: 'Week', label: 'Tjedan' },
  { value: 'Month', label: 'Mjesec' },
  { value: 'AllTime', label: 'Ukupno' },
];

/** Group leaderboard for this week, this month or all time. */
@Component({
  selector: 'app-leaderboard',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Alert, AppHeader, LeaderboardRow, RouterLink, SegmentedControl, Spinner],
  templateUrl: './leaderboard.html',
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
