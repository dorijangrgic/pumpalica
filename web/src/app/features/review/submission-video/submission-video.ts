import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  linkedSignal,
  resource,
} from '@angular/core';
import { ApiService } from '@core/api/api.service';
import { Submission } from '@core/api/models';
import { AuthService } from '@core/auth/auth.service';
import { clock, unitShort, weekdayShort } from '@core/format';
import { Avatar } from '@shared/ui/avatar/avatar';
import { Spinner } from '@shared/ui/spinner/spinner';

/** A submitted video with the on-device result and who sent it. Loads its own playback link. */
@Component({
  selector: 'app-submission-video',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'card block overflow-hidden' },
  imports: [Avatar, Spinner],
  templateUrl: './submission-video.html',
})
export class SubmissionVideo {
  private readonly api = inject(ApiService);
  private readonly auth = inject(AuthService);

  readonly submission = input.required<Submission>();

  protected readonly video = resource({
    params: () => this.submission().id,
    loader: ({ params }) => this.api.getVideoUrl(params),
  });
  /** The player could not play the file; starts over for every new video. */
  protected readonly playbackFailed = linkedSignal({
    source: this.submission,
    computation: () => false,
  });
  protected readonly failed = computed(
    () => this.playbackFailed() || this.video.status() === 'error',
  );

  protected readonly unit = computed(() => (unitShort(this.submission().unit) === 's' ? ' s' : ''));
  protected readonly sentAt = computed(() => {
    const sentAt = this.submission().submittedAt;
    const tz = this.auth.timeZone();
    return sentAt ? `${weekdayShort(sentAt, tz)} u ${clock(sentAt, tz)}` : '';
  });
}
