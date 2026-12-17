import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { avatarColours } from '@core/format';

/** A member's initial on a colour that stays the same for that user everywhere in the app. */
@Component({
  selector: 'app-avatar',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'inline-flex shrink-0' },
  templateUrl: './avatar.html',
})
export class Avatar {
  readonly userId = input.required<number>();
  readonly name = input.required<string>();
  readonly size = input(40);

  protected readonly colours = computed(() => avatarColours(this.userId()));
  protected readonly initial = computed(() => (this.name().trim()[0] ?? '?').toUpperCase());
}
