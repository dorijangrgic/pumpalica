import { ChangeDetectionStrategy, Component, input } from '@angular/core';

export type ButtonVariant = 'primary' | 'secondary' | 'outline' | 'dark';

/**
 * The submit button of a form. While `busy` it is disabled and shows `busyLabel` (if given)
 * instead of its content, so a form is never sent twice.
 */
@Component({
  selector: 'app-submit-button',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'flex flex-col' },
  templateUrl: './submit-button.html',
})
export class SubmitButton {
  readonly busy = input(false);
  readonly busyLabel = input<string>();
  readonly disabled = input(false);
  readonly variant = input<ButtonVariant>('primary');
  /** `md` is the shorter button used inside cards. */
  readonly size = input<'lg' | 'md'>('lg');
}
