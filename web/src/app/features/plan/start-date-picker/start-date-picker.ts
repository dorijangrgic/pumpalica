import { ChangeDetectionStrategy, Component, input, model } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { DateOption } from '@core/format';

/** First day of the week, picked from a list of upcoming days. Bind with `[(value)]`. */
@Component({
  selector: 'app-start-date-picker',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'block' },
  imports: [FormsModule],
  templateUrl: './start-date-picker.html',
})
export class StartDatePicker {
  readonly options = input.required<DateOption[]>();
  readonly value = model.required<string>();
}
