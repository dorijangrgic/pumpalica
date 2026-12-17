import { ChangeDetectionStrategy, Component, inject, input, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ApiService } from '@core/api/api.service';
import { errorMessage } from '@core/api/errors';
import { GroupDetails } from '@core/api/models';
import { Alert } from '@shared/ui/alert/alert';
import { FormField } from '@shared/ui/form-field/form-field';
import { Icon } from '@shared/ui/icon/icon';
import { SubmitButton } from '@shared/ui/submit-button/submit-button';

/** One field that adds an existing user by username, or sends an invitation when it holds an e-mail. */
@Component({
  selector: 'app-add-member-form',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'block' },
  imports: [Alert, FormField, FormsModule, Icon, SubmitButton],
  templateUrl: './add-member-form.html',
})
export class AddMemberForm {
  private readonly api = inject(ApiService);

  readonly groupId = input.required<number>();
  /** A user was added; carries the group with its new member list. */
  readonly memberAdded = output<GroupDetails>();
  /** An invitation was sent by e-mail. */
  readonly invited = output<void>();

  protected value = '';
  protected readonly busy = signal(false);
  protected readonly note = signal<string | null>(null);
  protected readonly error = signal<string | null>(null);

  protected isEmail(): boolean {
    return this.value.includes('@');
  }

  protected async submit(): Promise<void> {
    const value = this.value.trim();
    if (!value) {
      return;
    }
    this.busy.set(true);
    this.error.set(null);
    this.note.set(null);
    try {
      if (value.includes('@')) {
        await this.api.invite(this.groupId(), value);
        this.note.set(`Pozivnica je poslana na ${value}.`);
        this.invited.emit();
      } else {
        this.memberAdded.emit(await this.api.addMembers(this.groupId(), [value]));
        this.note.set(`${value} je dodan/a u grupu.`);
      }
      this.value = '';
    } catch (e) {
      this.error.set(errorMessage(e));
    } finally {
      this.busy.set(false);
    }
  }
}
