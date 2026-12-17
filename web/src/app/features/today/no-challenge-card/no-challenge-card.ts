import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { WeekSummary } from '@core/api/models';
import { weekdayDate } from '@core/format';

/** Shown on days without a challenge: when the next week starts, or a nudge to plan one. */
@Component({
  selector: 'app-no-challenge-card',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink],
  host: { class: 'card flex flex-col gap-3 p-6' },
  templateUrl: './no-challenge-card.html',
})
export class NoChallengeCard {
  readonly nextWeek = input<WeekSummary | null>(null);
  readonly timeZone = input.required<string>();

  protected startLabel(week: WeekSummary): string {
    return weekdayDate(week.startsAt, this.timeZone());
  }
}
