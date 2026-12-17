import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { Challenge, WeekDetails } from '@core/api/models';
import { challengeUnitWord, weekdayShort } from '@core/format';
import { Icon } from '@shared/ui/icon/icon';

type DayState = 'pass' | 'fail' | 'pending' | 'today' | 'missed' | 'future';

interface DayCircle {
  id: number;
  label: string;
  number: number;
  state: DayState;
  title: string;
}

/** Seven circles, one per day of the week, showing how each of my days went. */
@Component({
  selector: 'app-week-progress',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'block' },
  imports: [Icon],
  templateUrl: './week-progress.html',
})
export class WeekProgress {
  readonly week = input.required<WeekDetails>();
  readonly todayChallengeId = input<number>();
  readonly timeZone = input.required<string>();
  /** Current time in ms, so the circles move on when a day ends. */
  readonly now = input.required<number>();

  protected readonly days = computed<DayCircle[]>(() =>
    this.week().days.map((c) => ({
      id: c.id,
      label: weekdayShort(c.startsAt, this.timeZone()),
      number: c.dayIndex + 1,
      title: `${c.target} ${challengeUnitWord(c)}`,
      state: dayState(c, c.id === this.todayChallengeId(), this.now()),
    })),
  );
}

function dayState(c: Challenge, isToday: boolean, now: number): DayState {
  const s = c.mySubmission;
  if (s?.finalVerdict === 'Pass') return 'pass';
  if (s?.finalVerdict === 'Fail') return 'fail';
  if (s?.status === 'Submitted') return 'pending';
  if (isToday) return 'today';
  return Date.parse(c.endsAt) <= now ? 'missed' : 'future';
}
