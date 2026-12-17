import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Challenge, WeekDetails } from '@core/api/models';
import { challengeLabel, weekdayShort } from '@core/format';

/** The running week: its seven days with today highlighted, and a link to the current standings. */
@Component({
  selector: 'app-active-week-card',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink],
  host: { class: 'card flex flex-col gap-3 px-5 py-[18px]' },
  templateUrl: './active-week-card.html',
})
export class ActiveWeekCard {
  readonly week = input.required<WeekDetails>();
  readonly timeZone = input.required<string>();

  protected readonly label = challengeLabel;

  protected dayLabel(iso: string): string {
    return weekdayShort(iso, this.timeZone());
  }

  protected isToday(day: Challenge): boolean {
    const now = Date.now();
    return Date.parse(day.startsAt) <= now && now < Date.parse(day.endsAt);
  }
}
