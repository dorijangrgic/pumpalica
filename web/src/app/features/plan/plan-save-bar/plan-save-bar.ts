import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { WeekStatus } from '@core/api/models';
import { Alert } from '@shared/ui/alert/alert';

/** The bar fixed at the bottom of the plan: save as a draft, publish, or save a published week. */
@Component({
  selector: 'app-plan-save-bar',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    class: 'fixed inset-x-0 bottom-0 z-30 border-t border-line bg-paper/95 backdrop-blur',
    style: 'padding-bottom: max(env(safe-area-inset-bottom), 1.25rem)',
  },
  imports: [Alert],
  templateUrl: './plan-save-bar.html',
})
export class PlanSaveBar {
  /** Status of the week being edited; null for a new week. */
  readonly status = input<WeekStatus | null>(null);
  readonly busy = input(false);
  readonly error = input<string | null>(null);
  /** true = publish (or save a published week), false = keep as a draft. */
  readonly save = output<boolean>();
}
