import { ChangeDetectionStrategy, Component, inject, input, signal } from '@angular/core';
import { Router } from '@angular/router';
import { ApiService } from '@core/api/api.service';
import { errorMessage } from '@core/api/errors';
import { GroupDetails } from '@core/api/models';
import { AuthService } from '@core/auth/auth.service';
import { CurrentGroupService } from '@core/group/current-group.service';
import { Alert } from '@shared/ui/alert/alert';

/** Leaves the group after a confirmation and moves on to another group or to onboarding. */
@Component({
  selector: 'app-leave-group-button',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'block' },
  imports: [Alert],
  templateUrl: './leave-group-button.html',
})
export class LeaveGroupButton {
  private readonly api = inject(ApiService);
  private readonly auth = inject(AuthService);
  private readonly groups = inject(CurrentGroupService);
  private readonly router = inject(Router);

  readonly group = input.required<GroupDetails>();

  protected readonly error = signal<string | null>(null);

  protected async leave(): Promise<void> {
    const group = this.group();
    if (
      !confirm(
        `Napustiti grupu ${group.name}? Bodovi ostaju zapisani, ali više nećeš vidjeti izazove.`,
      )
    ) {
      return;
    }
    this.error.set(null);
    try {
      await this.api.removeMember(group.id, this.auth.profile()!.id);
      await this.groups.reload();
      await this.router.navigateByUrl(this.groups.current() ? '/danas' : '/dobrodosli');
    } catch (e) {
      this.error.set(errorMessage(e));
    }
  }
}
