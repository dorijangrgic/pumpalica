import { ChangeDetectionStrategy, Component, input, model } from '@angular/core';
import { Icon } from '@shared/ui/icon/icon';

/** A number with − and + buttons next to it. Bind the number with `[(value)]`. */
@Component({
  selector: 'app-stepper',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'flex items-center gap-2' },
  imports: [Icon],
  templateUrl: './stepper.html',
})
export class Stepper {
  readonly value = model.required<number>();
  readonly step = input(1);
  readonly min = input(0);
  /** Small text after the number, e.g. "s" or "×". */
  readonly unit = input('');
  /** What the number is about, for screen readers (e.g. "za Pon"). */
  readonly label = input('');

  protected change(direction: 1 | -1): void {
    this.value.update((n) => Math.max(this.min(), n + direction * this.step()));
  }
}
