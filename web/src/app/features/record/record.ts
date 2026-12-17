import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  OnInit,
  computed,
  inject,
  input,
  signal,
} from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { ApiService } from '@core/api/api.service';
import { errorMessage } from '@core/api/errors';
import { Challenge } from '@core/api/models';
import { challengeLabel, unitShort } from '@core/format';
import { CurrentGroupService } from '@core/group/current-group.service';
import { VideoAnalysisService } from '@core/video/video-analysis.service';
import { VideoUploadService } from '@core/video/video-upload.service';
import { Alert } from '@shared/ui/alert/alert';
import { Icon } from '@shared/ui/icon/icon';
import { Spinner } from '@shared/ui/spinner/spinner';
import { Stepper } from '@shared/ui/stepper/stepper';
import { UploadProgress } from './upload-progress/upload-progress';
import { VideoPicker } from './video-picker/video-picker';

type Step = 'pick' | 'review' | 'sending';

/** Record (or pick) today's video, count the result, and send it to the group. */
@Component({
  selector: 'app-record',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Alert, Icon, RouterLink, Spinner, Stepper, UploadProgress, VideoPicker],
  templateUrl: './record.html',
})
export class RecordVideo implements OnInit {
  protected readonly analysis = inject(VideoAnalysisService);
  private readonly api = inject(ApiService);
  private readonly uploads = inject(VideoUploadService);
  private readonly groups = inject(CurrentGroupService);
  private readonly router = inject(Router);

  readonly challengeId = input.required<string>();

  protected readonly loading = signal(true);
  protected readonly challenge = signal<Challenge | null>(null);
  protected readonly step = signal<Step>('pick');
  protected readonly file = signal<File | null>(null);
  protected readonly videoUrl = signal<string | null>(null);
  protected readonly count = signal(0);
  protected readonly progress = signal(0);
  protected readonly error = signal<string | null>(null);

  protected readonly label = computed(() => {
    const c = this.challenge();
    return c ? challengeLabel(c) : '';
  });
  protected readonly unit = computed(() => {
    const c = this.challenge();
    return c ? unitShort(c.unit) : '';
  });

  protected readonly countStep = computed(() => (this.challenge()?.unit === 'Seconds' ? 5 : 1));

  constructor() {
    inject(DestroyRef).onDestroy(() => this.revokePreview());
  }

  async ngOnInit(): Promise<void> {
    try {
      await this.groups.ensureLoaded();
      const groupId = this.groups.currentId();
      const today = groupId !== null ? await this.api.getToday(groupId) : null;
      const challenge = today?.challenge;
      if (challenge && challenge.id === Number(this.challengeId())) {
        this.challenge.set(challenge);
        this.count.set(challenge.target);
      } else {
        this.error.set(
          'Ovaj izazov više nije otvoren. Video se može poslati samo za današnji dan.',
        );
      }
    } catch (e) {
      this.error.set(errorMessage(e));
    } finally {
      this.loading.set(false);
    }
  }

  protected async onFile(file: File): Promise<void> {
    this.revokePreview();
    this.file.set(file);
    this.videoUrl.set(URL.createObjectURL(file));
    this.error.set(null);
    this.step.set('review');

    const result = await this.analysis.analyze(file, this.challenge()!);
    if (result) {
      this.count.set(result.result);
    }
  }

  protected reset(): void {
    this.revokePreview();
    this.file.set(null);
    this.step.set('pick');
  }

  protected async send(): Promise<void> {
    const file = this.file();
    const challenge = this.challenge();
    if (!file || !challenge) {
      return;
    }
    this.step.set('sending');
    this.progress.set(0);
    this.error.set(null);
    try {
      const ticket = await this.api.startUpload(challenge.id);
      await this.uploads.upload(ticket.uploadUrl, file, (p) => this.progress.set(p));
      await this.api.confirmSubmission(ticket.submissionId, {
        videoId: ticket.videoId,
        aiResult: this.count(),
        aiDetails: null,
      });
      await this.router.navigateByUrl('/danas');
    } catch (e) {
      this.error.set(errorMessage(e, 'Slanje nije uspjelo. Pokušaj ponovo.'));
      this.step.set('review');
    }
  }

  private revokePreview(): void {
    const url = this.videoUrl();
    if (url) {
      URL.revokeObjectURL(url);
      this.videoUrl.set(null);
    }
  }
}
