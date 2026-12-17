import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { LeaderboardEntry } from '@core/api/models';
import { points } from '@core/format';
import { Avatar } from '@shared/ui/avatar/avatar';
import { Icon } from '@shared/ui/icon/icon';

/** One member on the leaderboard: rank, avatar, streak, weeks won and points. Mine is highlighted. */
@Component({
  selector: 'app-leaderboard-row',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    class: 'flex items-center gap-3 rounded-2xl border border-line px-4 py-3',
    '[class.bg-brand-soft]': 'isMe()',
    '[class.bg-card]': '!isMe()',
  },
  imports: [Avatar, Icon],
  templateUrl: './leaderboard-row.html',
})
export class LeaderboardRow {
  readonly entry = input.required<LeaderboardEntry>();
  readonly myUserId = input<number>();

  protected readonly isMe = computed(() => this.entry().userId === this.myUserId());
  protected readonly pointsLabel = computed(() => points(this.entry().points));
}
