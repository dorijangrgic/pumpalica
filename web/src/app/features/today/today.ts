import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  computed,
  effect,
  inject,
  signal,
} from '@angular/core';
import { ApiService } from '@core/api/api.service';
import { errorMessage } from '@core/api/errors';
import { Today as TodayData, WeekDetails, WeekSummary } from '@core/api/models';
import { AuthService } from '@core/auth/auth.service';
import { weekdayDate } from '@core/format';
import { CurrentGroupService } from '@core/group/current-group.service';
import { ReviewCountService } from '@core/group/review-count.service';
import { AppHeader } from '@shared/layout/app-header/app-header';
import { Alert } from '@shared/ui/alert/alert';
import { ConfirmEmailBanner } from '@shared/ui/confirm-email-banner/confirm-email-banner';
import { Spinner } from '@shared/ui/spinner/spinner';
import { ChallengeCard } from './challenge-card/challenge-card';
import { GroupToday } from './group-today/group-today';
import { NoChallengeCard } from './no-challenge-card/no-challenge-card';
import { ReviewBanner } from './review-banner/review-banner';
import { WeekProgress } from './week-progress/week-progress';

/** The home screen: today's challenge for the current group. Each part is its own component. */
@Component({
  selector: 'app-today',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    Alert,
    AppHeader,
    ChallengeCard,
    ConfirmEmailBanner,
    GroupToday,
    NoChallengeCard,
    ReviewBanner,
    Spinner,
    WeekProgress,
  ],
  templateUrl: './today.html',
})
export class Today {
  protected readonly auth = inject(AuthService);
  protected readonly reviews = inject(ReviewCountService);
  private readonly api = inject(ApiService);
  private readonly groups = inject(CurrentGroupService);

  protected readonly loading = signal(true);
  protected readonly error = signal<string | null>(null);
  protected readonly today = signal<TodayData | null>(null);
  protected readonly week = signal<WeekDetails | null>(null);
  protected readonly nextWeek = signal<WeekSummary | null>(null);
  /** Ticks every 30 s so countdowns and day states move on. */
  protected readonly now = signal(Date.now());

  protected readonly groupTimeZone = computed(
    () => this.groups.current()?.timeZone ?? this.auth.timeZone(),
  );

  protected readonly subtitle = computed(() => {
    const t = this.today();
    if (t?.challenge && t.dayNumber) {
      return `Dan ${t.dayNumber} od 7 · ${weekdayDate(t.challenge.startsAt, this.groupTimeZone())}`;
    }
    return weekdayDate(new Date(this.now()), this.auth.timeZone());
  });

  constructor() {
    effect(() => {
      if (this.groups.currentId() !== null) {
        void this.load();
      }
    });

    const timer = setInterval(() => this.now.set(Date.now()), 30_000);
    inject(DestroyRef).onDestroy(() => clearInterval(timer));
  }

  async load(): Promise<void> {
    const groupId = this.groups.currentId();
    if (groupId === null) {
      return;
    }
    this.loading.set(true);
    this.error.set(null);
    try {
      const today = await this.api.getToday(groupId);
      const [week, weeks] = await Promise.all([
        today.weekId ? this.api.getWeek(today.weekId) : Promise.resolve(null),
        today.challenge ? Promise.resolve([]) : this.api.getWeeks(groupId),
      ]);
      this.today.set(today);
      this.week.set(week);
      this.nextWeek.set(
        weeks
          .filter((w) => w.status === 'Scheduled')
          .sort((a, b) => Date.parse(a.startsAt) - Date.parse(b.startsAt))[0] ?? null,
      );
      void this.reviews.refresh(groupId);
    } catch (e) {
      this.error.set(errorMessage(e));
    } finally {
      this.loading.set(false);
    }
  }
}
