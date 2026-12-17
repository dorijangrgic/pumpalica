import { ChangeDetectionStrategy, Component, computed, input, model } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Exercise, ExerciseType } from '@core/api/models';
import { Stepper } from '@shared/ui/stepper/stepper';
import { DEFAULT_TARGETS, DayRow } from '../day-row';

/** One day of the plan: the exercise, its target (with − / + steps) and a name for a custom one. */
@Component({
  selector: 'app-plan-day-row',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'flex flex-col gap-2 rounded-[14px] border border-line bg-card py-2 pr-2 pl-3.5' },
  imports: [FormsModule, Stepper],
  templateUrl: './plan-day-row.html',
})
export class PlanDayRow {
  readonly row = model.required<DayRow>();
  readonly dayLabel = input.required<string>();
  readonly exercises = input.required<Exercise[]>();

  protected readonly isSeconds = computed(
    () => this.exercises().find((e) => e.type === this.row().type)?.unit === 'Seconds',
  );

  protected readonly step = computed(() => (this.isSeconds() ? 10 : 5));

  protected setType(type: ExerciseType): void {
    this.row.update((row) => ({ ...row, type, target: DEFAULT_TARGETS[type] }));
  }

  protected setTitle(title: string): void {
    this.row.update((row) => ({ ...row, title }));
  }

  protected setTarget(target: number): void {
    this.row.update((row) => ({ ...row, target }));
  }
}
