import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { WeekSummary } from '@core/api/models';
import { weekRange } from '@core/format';

/** The next planned week (draft or published) with a link to edit it, or a link to plan one. */
@Component({
  selector: 'app-next-week-card',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink],
  host: { class: 'card flex items-center justify-between gap-3 px-5 py-4' },
  templateUrl: './next-week-card.html',
})
export class NextWeekCard {
  readonly week = input<WeekSummary | null>(null);
  readonly myUserId = input<number>();
  readonly timeZone = input.required<string>();

  protected range(week: WeekSummary): string {
    return weekRange(week.startsAt, week.endsAt, this.timeZone());
  }
}
