import { ChangeDetectionStrategy, Component, OnInit, inject, input, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { ApiService } from '@core/api/api.service';
import { errorMessage } from '@core/api/errors';
import { InvitationPreview } from '@core/api/models';
import { AuthService } from '@core/auth/auth.service';
import { CurrentGroupService } from '@core/group/current-group.service';
import { Alert } from '@shared/ui/alert/alert';
import { AuthHeading } from '@shared/ui/auth-heading/auth-heading';
import { Spinner } from '@shared/ui/spinner/spinner';

/**
 * Opened from the invitation e-mail: /pozivnica/:token. Shows who invites whom; a signed-in user joins
 * with one tap, anyone else registers (or signs in) first and comes back here.
 */
@Component({
  selector: 'app-invitation',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Alert, AuthHeading, RouterLink, Spinner],
  templateUrl: './invitation.html',
})
export class InvitationPage implements OnInit {
  protected readonly auth = inject(AuthService);
  private readonly api = inject(ApiService);
  private readonly groups = inject(CurrentGroupService);
  private readonly router = inject(Router);

  readonly token = input.required<string>();

  protected readonly loading = signal(true);
  protected readonly busy = signal(false);
  protected readonly preview = signal<InvitationPreview | null>(null);
  protected readonly error = signal<string | null>(null);

  protected get here(): string {
    return `/pozivnica/${encodeURIComponent(this.token())}`;
  }

  async ngOnInit(): Promise<void> {
    try {
      this.preview.set(await this.api.previewInvitation(this.token()));
    } catch (e) {
      this.error.set(errorMessage(e, 'Pozivnica je istekla ili ne postoji.'));
    } finally {
      this.loading.set(false);
    }
  }

  protected async accept(): Promise<void> {
    this.busy.set(true);
    this.error.set(null);
    try {
      const joined = await this.api.acceptInvitation(this.token());
      await this.groups.reload();
      this.groups.select(joined.groupId);
      // Accepting an invitation also confirms the e-mail address.
      await this.auth.loadProfile();
      await this.router.navigateByUrl('/danas');
    } catch (e) {
      this.error.set(errorMessage(e));
    } finally {
      this.busy.set(false);
    }
  }
}
