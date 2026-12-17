import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Icon } from '../icon/icon';

/** Title of an inner screen with a back arrow, optionally with a small line above the title. */
@Component({
  selector: 'app-page-header',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Icon, RouterLink],
  host: { class: 'flex items-center gap-3' },
  templateUrl: './page-header.html',
})
export class PageHeader {
  readonly title = input.required<string>();
  /** Where the back arrow goes. */
  readonly backLink = input.required<string>();
  readonly eyebrow = input<string | null | undefined>();
}
