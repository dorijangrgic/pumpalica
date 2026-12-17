import { ChangeDetectionStrategy, Component, input } from '@angular/core';

export type AlertTone = 'error' | 'success' | 'info';

/** An error or a confirmation under a form. Hidden while the message is empty. */
@Component({
  selector: 'app-alert',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'block', '[class.hidden]': '!message()' },
  templateUrl: './alert.html',
})
export class Alert {
  readonly message = input<string | null | undefined>();
  readonly tone = input<AlertTone>('error');
}
