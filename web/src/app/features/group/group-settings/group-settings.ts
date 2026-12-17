import {
  ChangeDetectionStrategy,
  Component,
  inject,
  input,
  linkedSignal,
  output,
  signal,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { ApiService } from '@core/api/api.service';
import { errorMessage } from '@core/api/errors';
import { GroupDetails } from '@core/api/models';
import { CurrentGroupService } from '@core/group/current-group.service';
import { Alert } from '@shared/ui/alert/alert';
import { FormField } from '@shared/ui/form-field/form-field';
import { Icon } from '@shared/ui/icon/icon';
import { SubmitButton } from '@shared/ui/submit-button/submit-button';

/** Admin only: rename the group or delete it with everything in it. */
@Component({
  selector: 'app-group-settings',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'block' },
  imports: [Alert, FormField, FormsModule, Icon, SubmitButton],
  templateUrl: './group-settings.html',
})
export class GroupSettings {
  private readonly api = inject(ApiService);
  private readonly groups = inject(CurrentGroupService);
  private readonly router = inject(Router);

  readonly group = input.required<GroupDetails>();
  /** The group was renamed; carries the updated group. */
  readonly renamed = output<GroupDetails>();

  /** Follows the group's name until the user types. */
  protected readonly name = linkedSignal(() => this.group().name);
  protected readonly busy = signal(false);
  protected readonly note = signal<string | null>(null);
  protected readonly error = signal<string | null>(null);

  protected canSave(): boolean {
    const name = this.name().trim();
    return name.length > 0 && name !== this.group().name;
  }

  protected async rename(): Promise<void> {
    if (!this.canSave()) {
      return;
    }
    this.busy.set(true);
    this.error.set(null);
    try {
      const updated = await this.api.updateGroup(this.group().id, { name: this.name().trim() });
      this.renamed.emit(updated);
      await this.groups.reload();
      this.note.set('Ime grupe je spremljeno.');
    } catch (e) {
      this.error.set(errorMessage(e));
    } finally {
      this.busy.set(false);
    }
  }

  protected async delete(): Promise<void> {
    const group = this.group();
    if (
      !confirm(
        `Obrisati grupu ${group.name}? Brišu se svi tjedni, videi, glasovi i bodovi grupe. Ovo se ne može vratiti.`,
      )
    ) {
      return;
    }
    this.busy.set(true);
    this.error.set(null);
    try {
      await this.api.deleteGroup(group.id);
      await this.groups.reload();
      await this.router.navigateByUrl(this.groups.current() ? '/danas' : '/dobrodosli');
    } catch (e) {
      this.error.set(errorMessage(e));
    } finally {
      this.busy.set(false);
    }
  }
}
