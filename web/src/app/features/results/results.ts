import {
  ChangeDetectionStrategy,
  Component,
  OnInit,
  computed,
  inject,
  input,
  signal,
} from '@angular/core';
import { RouterLink } from '@angular/router';
import { ApiService } from '@core/api/api.service';
import { errorMessage } from '@core/api/errors';
import { WeekDetails, WeekResults, WeekStanding } from '@core/api/models';
import { AuthService } from '@core/auth/auth.service';
import { weekRange } from '@core/format';
import { CurrentGroupService } from '@core/group/current-group.service';
import { Alert } from '@shared/ui/alert/alert';
import { Icon } from '@shared/ui/icon/icon';
import { PageHeader } from '@shared/ui/page-header/page-header';
import { Spinner } from '@shared/ui/spinner/spinner';
import { MyWeekSummary } from './my-week-summary/my-week-summary';
import { Podium } from './podium/podium';
import { StandingsList } from './standings-list/standings-list';

/** Standings of one week: the winner, a podium, my days and the rest of the group. */
@Component({
  selector: 'app-results',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Alert, Icon, MyWeekSummary, PageHeader, Podium, RouterLink, Spinner, StandingsList],
  templateUrl: './results.html',
})
export class Results implements OnInit {
  private readonly api = inject(ApiService);
  private readonly auth = inject(AuthService);
  private readonly groups = inject(CurrentGroupService);

  readonly weekId = input.required<string>();

  protected readonly loading = signal(true);
  protected readonly error = signal<string | null>(null);
  protected readonly results = signal<WeekResults | null>(null);
  protected readonly week = signal<WeekDetails | null>(null);

  protected readonly timeZone = computed(
    () => this.groups.current()?.timeZone ?? this.auth.timeZone(),
  );
  protected readonly myUserId = computed(() => this.auth.profile()?.id);
  /** Sorted by rank. */
  protected readonly standings = computed(() =>
    [...(this.results()?.standings ?? [])].sort((a, b) => a.rank - b.rank),
  );

  protected readonly mine = computed(
    () => this.standings().find((s) => s.userId === this.auth.profile()?.id) ?? null,
  );
  protected readonly winners = computed(() => this.standings().filter((s) => s.isWinner));

  protected readonly rangeLabel = computed(() => {
    const w = this.week();
    return w ? weekRange(w.startsAt, w.endsAt, this.timeZone()) : '';
  });

  protected readonly headline = computed(() => {
    if (this.results()?.status !== 'Finished') {
      return 'Tjedan još traje';
    }
    const winners = this.winners();
    if (winners.length === 0) return 'Nitko nije pobijedio';
    if (winners.length > 1) return `Pobjednici: ${winners.map((w) => this.nameOf(w)).join(', ')}`;
    return winners[0].userId === this.auth.profile()?.id
      ? 'Pobijedio/la si!'
      : `${winners[0].username} je pobijedio/la!`;
  });

  protected readonly subline = computed(() => {
    const top = this.standings()[0];
    if (!top) return '';
    return top.passedDays === 7 ? 'Savršen tjedan: 7 od 7 dana' : `${top.passedDays} od 7 dana`;
  });

  protected readonly rest = computed(() => this.standings().slice(3));

  async ngOnInit(): Promise<void> {
    const id = Number(this.weekId());
    try {
      const [results, week] = await Promise.all([
        this.api.getWeekResults(id),
        this.api.getWeek(id),
      ]);
      this.results.set(results);
      this.week.set(week);
    } catch (e) {
      this.error.set(errorMessage(e));
    } finally {
      this.loading.set(false);
    }
  }

  protected nameOf(s: WeekStanding): string {
    return s.userId === this.auth.profile()?.id ? 'Ti' : s.username;
  }
}
