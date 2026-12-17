import { ChangeDetectionStrategy, Component, inject, input, signal } from '@angular/core';
import { Router } from '@angular/router';
import { ApiService } from '@core/api/api.service';
import { errorMessage } from '@core/api/errors';
import { Alert } from '@shared/ui/alert/alert';

/** Deletes a week that has not started yet, after a confirmation, and goes back to the group. */
@Component({
  selector: 'app-delete-week-button',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'block' },
  imports: [Alert],
  templateUrl: './delete-week-button.html',
})
export class DeleteWeekButton {
  private readonly api = inject(ApiService);
  private readonly router = inject(Router);

  readonly weekId = input.required<number>();

  protected readonly error = signal<string | null>(null);

  protected async delete(): Promise<void> {
    if (!confirm('Obrisati ovaj tjedan?')) {
      return;
    }
    this.error.set(null);
    try {
      await this.api.deleteWeek(this.weekId());
      await this.router.navigateByUrl('/grupa');
    } catch (e) {
      this.error.set(errorMessage(e));
    }
  }
}
