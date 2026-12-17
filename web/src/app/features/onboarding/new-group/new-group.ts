import { ChangeDetectionStrategy, Component, inject, input, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { ApiService } from '@core/api/api.service';
import { errorMessage } from '@core/api/errors';
import { AuthService, browserTimeZone } from '@core/auth/auth.service';
import { CurrentGroupService } from '@core/group/current-group.service';
import { Alert } from '@shared/ui/alert/alert';
import { AuthHeading } from '@shared/ui/auth-heading/auth-heading';
import { FormField } from '@shared/ui/form-field/form-field';
import { PageHeader } from '@shared/ui/page-header/page-header';
import { SubmitButton } from '@shared/ui/submit-button/submit-button';
import { PeoplePicker } from './people-picker/people-picker';
import { Person } from './people-picker/person';

/**
 * Creates a group. As /dobrodosli it is the first screen for someone with no group yet;
 * as /grupa/nova it adds another group.
 */
@Component({
  selector: 'app-new-group',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Alert, AuthHeading, FormField, FormsModule, PageHeader, PeoplePicker, SubmitButton],
  templateUrl: './new-group.html',
})
export class NewGroup {
  protected readonly auth = inject(AuthService);
  private readonly api = inject(ApiService);
  private readonly groups = inject(CurrentGroupService);
  private readonly router = inject(Router);

  /** Set from the route data. */
  readonly welcome = input(false);

  protected name = '';
  protected readonly people = signal<Person[]>([]);
  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);

  protected async submit(): Promise<void> {
    this.busy.set(true);
    this.error.set(null);
    try {
      const people = this.people();
      const created = await this.api.createGroup({
        name: this.name.trim(),
        timeZone: browserTimeZone(),
        usernames: people.filter((p) => p.kind === 'user').map((p) => p.value),
        inviteEmails: people.filter((p) => p.kind === 'invite').map((p) => p.value),
      });
      await this.groups.reload();
      this.groups.select(created.id);
      await this.router.navigateByUrl('/grupa');
    } catch (e) {
      this.error.set(errorMessage(e));
    } finally {
      this.busy.set(false);
    }
  }
}
