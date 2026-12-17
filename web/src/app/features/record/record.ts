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
import { ApiService } from '../../core/api/api.service';
import { errorMessage } from '../../core/api/errors';
import { Challenge } from '../../core/api/models';
import { CurrentGroupService } from '../../core/group/current-group.service';
import { challengeLabel, unitShort } from '../../core/format';
import { VideoAnalysisService } from '../../core/video/video-analysis.service';
import { VideoUploadService } from '../../core/video/video-upload.service';
import { Icon } from '../../shared/icon';
import { Spinner } from '../../shared/spinner';

type Step = 'pick' | 'review' | 'sending';

/** Record (or pick) today's video, count the result, and send it to the group. */
@Component({
  selector: 'app-record',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Icon, RouterLink, Spinner],
  template: `
    <main class="relative mx-auto flex min-h-dvh max-w-md flex-col bg-[#2A2724] text-white">
      <div
        class="absolute inset-x-0 top-0 z-10 flex items-center justify-between px-5"
        style="padding-top: max(env(safe-area-inset-top), 1.5rem)"
      >
        <a
          routerLink="/danas"
          aria-label="Natrag"
          class="flex size-11 items-center justify-center rounded-full bg-black/45 text-white"
        >
          <app-icon name="chevronLeft" />
        </a>
        @if (challenge(); as c) {
          <span class="rounded-full bg-black/45 px-3.5 py-2 text-sm font-semibold"
            >Dan {{ c.dayIndex + 1 }} · {{ label() }}</span
          >
        }
        <span class="w-11"></span>
      </div>

      <div class="flex flex-1 items-center justify-center">
        @if (videoUrl(); as src) {
          <video
            [src]="src"
            class="max-h-[70dvh] w-full object-contain"
            controls
            playsinline
          ></video>
        } @else if (loading()) {
          <app-spinner />
        } @else {
          <app-icon name="camera" [size]="64" [stroke]="1.5" class="text-white/30" />
        }
      </div>

      <section
        class="rounded-t-3xl bg-card px-5 pt-[22px] text-ink"
        style="padding-bottom: max(env(safe-area-inset-bottom), 2rem)"
      >
        @if (error()) {
          <p class="error-box mb-3" role="alert">{{ error() }}</p>
        }

        @if (!challenge() && !loading()) {
          <a routerLink="/danas" class="btn-secondary">Natrag na danas</a>
        } @else if (step() === 'pick') {
          <div class="flex flex-col gap-3">
            <p class="text-sm leading-relaxed text-ink-2">
              Postavi mobitel tako da se vidi cijelo tijelo, pa snimi cijelu vježbu u jednom komadu.
            </p>
            <label class="btn-primary">
              <app-icon name="camera" [size]="22" /> Snimi video
              <input
                type="file"
                accept="video/*"
                capture="user"
                class="sr-only"
                (change)="onFile($event)"
              />
            </label>
            <label class="btn-secondary">
              <app-icon name="upload" [size]="20" /> Odaberi iz galerije
              <input type="file" accept="video/*" class="sr-only" (change)="onFile($event)" />
            </label>
          </div>
        } @else {
          <div class="flex flex-col gap-3">
            @if (!analysis.available) {
              <div class="flex items-start gap-3">
                <span
                  class="flex size-8 shrink-0 items-center justify-center rounded-full bg-warn-soft font-bold text-warn-ink"
                  >!</span
                >
                <p class="text-sm leading-relaxed text-ink-2">
                  <b class="text-ink">AI brojanje stiže uskoro.</b> Do tada upiši koliko si
                  napravio/la, a grupa će pogledati video i odlučiti.
                </p>
              </div>
              <div class="flex items-center justify-between rounded-2xl bg-chip px-3 py-2">
                <span class="pl-1 text-sm font-semibold">Napravio/la sam</span>
                <div class="flex items-center gap-2">
                  <button
                    type="button"
                    class="flex size-10 items-center justify-center rounded-[10px] border border-line-2 bg-card"
                    aria-label="Manje"
                    (click)="adjust(-1)"
                  >
                    <app-icon name="minus" [size]="18" />
                  </button>
                  <output
                    class="w-14 text-center text-[17px] font-bold tracking-[-0.02em]"
                    aria-live="polite"
                    >{{ count()
                    }}<span class="text-xs font-medium text-muted">{{ unit() }}</span></output
                  >
                  <button
                    type="button"
                    class="flex size-10 items-center justify-center rounded-[10px] border border-line-2 bg-card"
                    aria-label="Više"
                    (click)="adjust(1)"
                  >
                    <app-icon name="plus" [size]="18" />
                  </button>
                </div>
              </div>
            }

            @if (step() === 'sending') {
              <div class="flex flex-col gap-2 py-2" role="status">
                <div class="h-2 overflow-hidden rounded-full bg-chip">
                  <div
                    class="h-full rounded-full bg-brand transition-[width]"
                    [style.width.%]="progress() * 100"
                  ></div>
                </div>
                <span class="text-center text-sm text-muted"
                  >Šaljem video… {{ (progress() * 100).toFixed(0) }} %</span
                >
              </div>
            } @else {
              <div class="grid grid-cols-2 gap-3">
                <button type="button" class="btn-secondary" (click)="reset()">Snimi ponovo</button>
                <button type="button" class="btn-primary h-[52px] text-base" (click)="send()">
                  Pošalji grupi
                </button>
              </div>
            }
          </div>
        }
      </section>
    </main>
  `,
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

  protected async onFile(event: Event): Promise<void> {
    const inputEl = event.target as HTMLInputElement;
    const picked = inputEl.files?.[0];
    if (!picked) {
      return;
    }
    // iOS Safari drops the picked file's data once the input is cleared, and the upload then sends 0 bytes.
    // Copy it into memory first.
    let file: File;
    try {
      file = new File([await picked.arrayBuffer()], picked.name, { type: picked.type });
    } finally {
      inputEl.value = '';
    }
    if (file.size === 0) {
      this.error.set('Video je prazan. Snimi ga ponovo ili odaberi drugi.');
      return;
    }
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

  protected adjust(delta: number): void {
    const c = this.challenge();
    const inc = c?.unit === 'Seconds' ? 5 : 1;
    this.count.update((n) => Math.max(0, n + delta * inc));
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
