import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { WeekDetails, WeekStanding } from '@core/api/models';
import { points, weekdayShort } from '@core/format';
import { Icon } from '@shared/ui/icon/icon';

/** My passes and points this week, with a circle for each day. */
@Component({
  selector: 'app-my-week-summary',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'flex flex-col gap-3.5' },
  imports: [Icon],
  templateUrl: './my-week-summary.html',
})
export class MyWeekSummary {
  readonly standing = input<WeekStanding | null>(null);
  readonly week = input<WeekDetails | null>(null);
  readonly timeZone = input.required<string>();

  protected readonly points = points;

  protected readonly days = computed(() =>
    (this.week()?.days ?? []).map((c) => ({
      label: weekdayShort(c.startsAt, this.timeZone()),
      passed: c.mySubmission?.finalVerdict === 'Pass',
      over: Date.parse(c.endsAt) <= Date.now(),
    })),
  );
}
