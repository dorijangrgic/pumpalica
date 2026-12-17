import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { AuthService } from '@core/auth/auth.service';
import { Avatar } from '@shared/ui/avatar/avatar';
import { ConfirmEmailBanner } from '@shared/ui/confirm-email-banner/confirm-email-banner';
import { Icon } from '@shared/ui/icon/icon';
import { PageHeader } from '@shared/ui/page-header/page-header';
import { ProfileForm } from './profile-form/profile-form';
import { PushSettings } from './push-settings/push-settings';

/** The profile screen: who I am, my settings, notifications and sign-out. */
@Component({
  selector: 'app-profile',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Avatar, ConfirmEmailBanner, Icon, PageHeader, ProfileForm, PushSettings],
  templateUrl: './profile.html',
})
export class Profile {
  protected readonly auth = inject(AuthService);
}
