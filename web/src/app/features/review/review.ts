import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  signal,
} from '@angular/core';
import { ApiService } from '@core/api/api.service';
import { errorMessage } from '@core/api/errors';
import { Submission } from '@core/api/models';
import { AuthService } from '@core/auth/auth.service';
import { unitShort, weekdayShort } from '@core/format';
import { CurrentGroupService } from '@core/group/current-group.service';
import { ReviewCountService } from '@core/group/review-count.service';
import { AppHeader } from '@shared/layout/app-header/app-header';
import { Alert } from '@shared/ui/alert/alert';
import { Spinner } from '@shared/ui/spinner/spinner';
import { StatusBadge } from '@shared/ui/status-badge/status-badge';
import { SubmissionVideo } from './submission-video/submission-video';
import { VoteButtons } from './vote-buttons/vote-buttons';

/** Watch the group's videos one by one and vote whether each attempt counts. */
@Component({
  selector: 'app-review',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Alert, AppHeader, Spinner, StatusBadge, SubmissionVideo, VoteButtons],
  templateUrl: './review.html',
})
export class Review {
  private readonly api = inject(ApiService);
  private readonly auth = inject(AuthService);
  private readonly groups = inject(CurrentGroupService);
  private readonly reviews = inject(ReviewCountService);

  protected readonly loading = signal(true);
  protected readonly error = signal<string | null>(null);
  protected readonly queue = signal<Submission[]>([]);

  protected readonly current = computed(() => this.queue()[0] ?? null);
  protected readonly subtitle = computed(() => {
    const s = this.current();
    return s
      ? `${weekdayShort(s.challengeStartsAt, this.auth.timeZone())} · ${s.title}, cilj ${s.target}${this.unit(s)}`
      : 'Ocijeni';
  });

  constructor() {
    effect(() => {
      if (this.groups.currentId() !== null) {
        void this.load();
      }
    });
  }

  async load(): Promise<void> {
    const groupId = this.groups.currentId();
    if (groupId === null) {
      return;
    }
    this.loading.set(true);
    this.error.set(null);
    try {
      this.queue.set(await this.api.getToReview(groupId));
      this.reviews.count.set(this.queue().length);
    } catch (e) {
      this.error.set(errorMessage(e));
    } finally {
      this.loading.set(false);
    }
  }

  /** The vote is saved: drop the video from the queue and show the next one. */
  protected next(submission: Submission): void {
    this.queue.update((q) => q.filter((s) => s.id !== submission.id));
    this.reviews.count.set(this.queue().length);
  }

  private unit(s: Submission): string {
    return unitShort(s.unit) === 's' ? ' s' : '';
  }
}
