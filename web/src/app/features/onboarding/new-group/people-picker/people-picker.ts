import { ChangeDetectionStrategy, Component, inject, model, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ApiService } from '@core/api/api.service';
import { errorMessage, errorStatus } from '@core/api/errors';
import { AuthService } from '@core/auth/auth.service';
import { Alert } from '@shared/ui/alert/alert';
import { Icon } from '@shared/ui/icon/icon';
import { Person } from './person';

/**
 * Collects the people for a new group. An e-mail becomes an invitation; anything else is checked
 * as an existing username first. Bind the list with `[(people)]`.
 */
@Component({
  selector: 'app-people-picker',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'field' },
  imports: [Alert, FormsModule, Icon],
  templateUrl: './people-picker.html',
})
export class PeoplePicker {
  private readonly api = inject(ApiService);
  private readonly auth = inject(AuthService);

  readonly people = model<Person[]>([]);

  protected value = '';
  protected readonly checking = signal(false);
  protected readonly error = signal<string | null>(null);

  protected async add(): Promise<void> {
    const value = this.value.trim();
    if (!value || this.checking()) {
      return;
    }
    if (this.people().some((p) => p.value.toLowerCase() === value.toLowerCase())) {
      this.value = '';
      return;
    }
    this.error.set(null);

    if (value.includes('@')) {
      this.people.update((list) => [...list, { kind: 'invite', value: value.toLowerCase() }]);
      this.value = '';
      return;
    }

    this.checking.set(true);
    try {
      const user = await this.api.lookupUser(value);
      if (user.id === this.auth.profile()?.id) {
        this.error.set('Ti si već u grupi.');
      } else {
        this.people.update((list) => [...list, { kind: 'user', value: user.username }]);
        this.value = '';
      }
    } catch (e) {
      this.error.set(
        errorStatus(e) === 404
          ? `Korisnik "${value}" ne postoji. Ako nema račun, upiši njegov e-mail.`
          : errorMessage(e),
      );
    } finally {
      this.checking.set(false);
    }
  }

  protected remove(value: string): void {
    this.people.update((list) => list.filter((p) => p.value !== value));
  }
}
