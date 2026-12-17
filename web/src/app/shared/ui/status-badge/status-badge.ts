import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { Icon, IconName } from '../icon/icon';

/** A big round icon that tops a result screen (e.g. "E-mail je potvrđen"). */
@Component({
  selector: 'app-status-badge',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Icon],
  host: { class: 'contents' },
  templateUrl: './status-badge.html',
})
export class StatusBadge {
  readonly icon = input.required<IconName>();
  readonly tone = input<'pass' | 'brand'>('pass');
}
