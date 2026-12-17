import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { pluralHr } from '@core/format';

/** A link to the review screen when videos of others wait for my vote. */
@Component({
  selector: 'app-review-banner',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink],
  host: { class: 'block' },
  templateUrl: './review-banner.html',
})
export class ReviewBanner {
  readonly count = input.required<number>();

  protected readonly label = computed(() => {
    const n = this.count();
    return `${n} ${pluralHr(n, 'video čeka', 'videa čekaju', 'videa čeka')} tvoju ocjenu`;
  });
}
