import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { WeekStanding } from '@core/api/models';
import { points } from '@core/format';
import { Avatar } from '@shared/ui/avatar/avatar';

interface PodiumPlace {
  standing: WeekStanding;
  height: number;
  first: boolean;
}

/** The top three of the week on a podium (second, first, third). */
@Component({
  selector: 'app-podium',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'flex items-end gap-2.5' },
  imports: [Avatar],
  templateUrl: './podium.html',
})
export class Podium {
  /** Standings sorted by rank. */
  readonly standings = input.required<WeekStanding[]>();
  readonly myUserId = input<number>();

  protected readonly places = computed<PodiumPlace[]>(() => {
    const [first, second, third] = this.standings();
    const places: PodiumPlace[] = [];
    if (second) places.push({ standing: second, height: 90, first: false });
    if (first) places.push({ standing: first, height: 130, first: true });
    if (third) places.push({ standing: third, height: 60, first: false });
    return places;
  });

  protected readonly points = points;

  protected nameOf(s: WeekStanding): string {
    return s.userId === this.myUserId() ? 'Ti' : s.username;
  }
}
