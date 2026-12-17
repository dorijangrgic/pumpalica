import { ChangeDetectionStrategy, Component, inject, input, output, signal } from '@angular/core';
import { ApiService } from '@core/api/api.service';
import { errorMessage } from '@core/api/errors';
import { Submission } from '@core/api/models';
import { Alert } from '@shared/ui/alert/alert';
import { Icon } from '@shared/ui/icon/icon';

/** "Ne vrijedi" / "Vrijedi" for one submission; emits once the vote is saved. */
@Component({
  selector: 'app-vote-buttons',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'block' },
  imports: [Alert, Icon],
  templateUrl: './vote-buttons.html',
})
export class VoteButtons {
  private readonly api = inject(ApiService);

  readonly submission = input.required<Submission>();
  readonly voted = output<Submission>();

  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);

  protected async vote(isPass: boolean): Promise<void> {
    const submission = this.submission();
    this.busy.set(true);
    this.error.set(null);
    try {
      await this.api.vote(submission.id, isPass);
      this.voted.emit(submission);
    } catch (e) {
      this.error.set(errorMessage(e));
    } finally {
      this.busy.set(false);
    }
  }
}
