import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { WeekStanding } from '@core/api/models';
import { points } from '@core/format';
import { Avatar } from '@shared/ui/avatar/avatar';

/** Ranked rows for everyone below the podium. Renders nothing when the list is empty. */
@Component({
  selector: 'app-standings-list',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'block' },
  imports: [Avatar],
  templateUrl: './standings-list.html',
})
export class StandingsList {
  readonly standings = input.required<WeekStanding[]>();
  readonly myUserId = input<number>();

  protected readonly points = points;

  protected nameOf(s: WeekStanding): string {
    return s.userId === this.myUserId() ? 'Ti' : s.username;
  }
}
