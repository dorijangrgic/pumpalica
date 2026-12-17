import { ChangeDetectionStrategy, Component, input } from '@angular/core';

/** The app name and a big heading at the top of the sign-in, sign-up and similar screens. */
@Component({
  selector: 'app-auth-heading',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'contents' },
  templateUrl: './auth-heading.html',
})
export class AuthHeading {
  readonly title = input.required<string>();
  readonly subtitle = input<string>();
  /** Show the app name above the heading. */
  readonly brand = input(true);
}
