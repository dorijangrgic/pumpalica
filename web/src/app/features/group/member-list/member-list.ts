import { ChangeDetectionStrategy, Component, inject, input, output, signal } from '@angular/core';
import { ApiService } from '@core/api/api.service';
import { errorMessage } from '@core/api/errors';
import { GroupDetails, GroupMember } from '@core/api/models';
import { Alert } from '@shared/ui/alert/alert';
import { Avatar } from '@shared/ui/avatar/avatar';
import { Icon } from '@shared/ui/icon/icon';
import { SectionHeading } from '@shared/ui/section-heading/section-heading';

/** The members of the group; an admin can remove anyone but themself. */
@Component({
  selector: 'app-member-list',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'block' },
  imports: [Alert, Avatar, Icon, SectionHeading],
  templateUrl: './member-list.html',
})
export class MemberList {
  private readonly api = inject(ApiService);

  readonly group = input.required<GroupDetails>();
  readonly myUserId = input<number>();
  /** A member was removed; the group should be loaded again. */
  readonly changed = output<void>();

  protected readonly error = signal<string | null>(null);

  protected async remove(member: GroupMember): Promise<void> {
    if (!confirm(`Izbaciti ${member.username} iz grupe?`)) {
      return;
    }
    this.error.set(null);
    try {
      await this.api.removeMember(this.group().id, member.userId);
      this.changed.emit();
    } catch (e) {
      this.error.set(errorMessage(e));
    }
  }
}
