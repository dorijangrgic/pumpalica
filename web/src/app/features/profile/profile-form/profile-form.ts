import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ApiService } from '@core/api/api.service';
import { errorMessage } from '@core/api/errors';
import { AuthService } from '@core/auth/auth.service';
import { Alert } from '@shared/ui/alert/alert';
import { FormField } from '@shared/ui/form-field/form-field';
import { SubmitButton } from '@shared/ui/submit-button/submit-button';

/** Username, daily reminder time and time zone of the signed-in user. */
@Component({
  selector: 'app-profile-form',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'block' },
  imports: [Alert, FormField, FormsModule, SubmitButton],
  templateUrl: './profile-form.html',
})
export class ProfileForm implements OnInit {
  private readonly auth = inject(AuthService);
  private readonly api = inject(ApiService);

  protected zones = Intl.supportedValuesOf('timeZone');
  protected username = '';
  protected reminder = '08:00';
  protected timeZone = '';
  protected readonly busy = signal(false);
  protected readonly saved = signal(false);
  protected readonly error = signal<string | null>(null);

  ngOnInit(): void {
    const me = this.auth.profile();
    if (me) {
      this.username = me.username;
      this.reminder = me.reminderTime.slice(0, 5);
      this.timeZone = me.timeZone;
      if (!this.zones.includes(me.timeZone)) {
        this.zones = [me.timeZone, ...this.zones];
      }
    }
  }

  protected async save(): Promise<void> {
    this.busy.set(true);
    this.saved.set(false);
    this.error.set(null);
    try {
      const timeZoneChanged = this.timeZone !== this.auth.profile()?.timeZone;
      this.auth.profile.set(
        await this.api.updateProfile({
          username: this.username.trim(),
          reminderTime: `${this.reminder}:00`,
          timeZone: this.timeZone,
        }),
      );
      if (timeZoneChanged) {
        // The API reads the zone from the access token, so take a fresh one right away.
        await this.auth.refresh();
      }
      this.saved.set(true);
    } catch (e) {
      this.error.set(errorMessage(e));
    } finally {
      this.busy.set(false);
    }
  }
}
