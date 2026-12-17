import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { MemberToday } from '@core/api/models';
import { Avatar } from '@shared/ui/avatar/avatar';
import { Icon } from '@shared/ui/icon/icon';

/** Every member's avatar, ticked when they already sent today's video. */
@Component({
  selector: 'app-group-today',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'card flex flex-col gap-3.5 px-5 py-[18px]' },
  imports: [Avatar, Icon],
  templateUrl: './group-today.html',
})
export class GroupToday {
  readonly members = input.required<MemberToday[]>();
  readonly myUserId = input<number>();

  protected readonly doneCount = computed(() => this.members().filter((m) => m.doneToday).length);
}
