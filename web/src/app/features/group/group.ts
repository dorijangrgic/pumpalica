import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  signal,
} from '@angular/core';
import { ApiService } from '@core/api/api.service';
import { errorMessage } from '@core/api/errors';
import { GroupDetails, Invitation, WeekDetails, WeekSummary } from '@core/api/models';
import { AuthService } from '@core/auth/auth.service';
import { pluralHr } from '@core/format';
import { CurrentGroupService } from '@core/group/current-group.service';
import { AppHeader } from '@shared/layout/app-header/app-header';
import { Alert } from '@shared/ui/alert/alert';
import { Spinner } from '@shared/ui/spinner/spinner';
import { ActiveWeekCard } from './active-week-card/active-week-card';
import { AddMemberForm } from './add-member-form/add-member-form';
import { GroupSettings } from './group-settings/group-settings';
import { LeaveGroupButton } from './leave-group/leave-group-button';
import { MemberList } from './member-list/member-list';
import { NextWeekCard } from './next-week-card/next-week-card';
import { PendingInvitations } from './pending-invitations/pending-invitations';

/** The group screen: loads the group and its weeks; each action lives in its own component. */
@Component({
  selector: 'app-group',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    ActiveWeekCard,
    AddMemberForm,
    Alert,
    AppHeader,
    GroupSettings,
    LeaveGroupButton,
    MemberList,
    NextWeekCard,
    PendingInvitations,
    Spinner,
  ],
  templateUrl: './group.html',
})
export class Group {
  private readonly auth = inject(AuthService);
  private readonly api = inject(ApiService);
  private readonly groups = inject(CurrentGroupService);

  protected readonly loading = signal(true);
  protected readonly error = signal<string | null>(null);
  protected readonly details = signal<GroupDetails | null>(null);
  protected readonly activeWeek = signal<WeekDetails | null>(null);
  protected readonly upcoming = signal<WeekSummary | null>(null);
  protected readonly invitations = signal<Invitation[]>([]);

  protected readonly myUserId = computed(() => this.auth.profile()?.id);
  protected readonly myTimeZone = this.auth.timeZone;
  protected readonly timeZone = computed(
    () => this.groups.current()?.timeZone ?? this.auth.timeZone(),
  );

  protected readonly membersLabel = computed(() => {
    const n = this.details()?.members.length ?? this.groups.current()?.memberCount ?? 0;
    return `${n} ${pluralHr(n, 'član', 'člana', 'članova')}`;
  });

  constructor() {
    effect(() => {
      const groupId = this.groups.currentId();
      if (groupId !== null) {
        void this.load(groupId);
      }
    });
  }

  protected reload(): void {
    const groupId = this.groups.currentId();
    if (groupId !== null) {
      void this.load(groupId);
    }
  }

  protected async reloadInvitations(): Promise<void> {
    const groupId = this.groups.currentId();
    if (groupId !== null) {
      this.invitations.set(await this.api.getPendingInvitations(groupId).catch(() => []));
    }
  }

  private async load(groupId: number): Promise<void> {
    this.loading.set(true);
    this.error.set(null);
    try {
      const [details, weeks, invitations] = await Promise.all([
        this.api.getGroup(groupId),
        this.api.getWeeks(groupId),
        this.api.getPendingInvitations(groupId).catch(() => [] as Invitation[]),
      ]);
      const active = weeks.find((w) => w.status === 'Active');
      this.details.set(details);
      this.invitations.set(invitations);
      this.activeWeek.set(active ? await this.api.getWeek(active.id) : null);
      this.upcoming.set(
        weeks
          .filter((w) => w.status === 'Scheduled' || w.status === 'Draft')
          .sort((a, b) => Date.parse(a.startsAt) - Date.parse(b.startsAt))[0] ?? null,
      );
    } catch (e) {
      this.error.set(errorMessage(e));
    } finally {
      this.loading.set(false);
    }
  }
}
