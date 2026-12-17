import { ChangeDetectionStrategy, Component, input } from '@angular/core';

/**
 * A labelled form control: the label text above whatever control is projected inside
 * (an `<input class="input">`, a `<select>`…). The label wraps the control, so no ids are needed.
 */
@Component({
  selector: 'app-form-field',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'contents' },
  templateUrl: './form-field.html',
})
export class FormField {
  readonly label = input.required<string>();
  /** Optional help text under the control. */
  readonly hint = input<string>();
}
