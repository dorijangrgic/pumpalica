import { ChangeDetectionStrategy, Component, input, model } from '@angular/core';

export interface SegmentOption<T> {
  value: T;
  label: string;
}

/** A row of tabs where exactly one option is selected; bind the selection with `[(value)]`. */
@Component({
  selector: 'app-segmented-control',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    class: 'grid gap-1 rounded-[14px] bg-line p-1',
    role: 'tablist',
    '[style.grid-template-columns]': '"repeat(" + options().length + ", minmax(0, 1fr))"',
  },
  templateUrl: './segmented-control.html',
})
export class SegmentedControl<T> {
  readonly options = input.required<readonly SegmentOption<T>[]>();
  readonly value = model.required<T>();
}
