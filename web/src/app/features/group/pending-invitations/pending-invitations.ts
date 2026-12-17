import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { Invitation } from '@core/api/models';
import { dayMonth } from '@core/format';

/** Invitations that were sent and not accepted yet. Renders nothing when there are none. */
@Component({
  selector: 'app-pending-invitations',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'block' },
  templateUrl: './pending-invitations.html',
})
export class PendingInvitations {
  readonly invitations = input.required<Invitation[]>();
  readonly timeZone = input.required<string>();

  protected expiry(invitation: Invitation): string {
    return dayMonth(invitation.expiresAt, this.timeZone());
  }
}
