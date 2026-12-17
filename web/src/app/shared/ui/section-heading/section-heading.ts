import { ChangeDetectionStrategy, Component, input } from '@angular/core';

/** Heading of a section inside a screen, with optional small text on the right. */
@Component({
  selector: 'app-section-heading',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'flex items-center justify-between' },
  templateUrl: './section-heading.html',
})
export class SectionHeading {
  readonly title = input.required<string>();
  readonly meta = input<string>();
}
