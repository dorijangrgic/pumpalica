import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  signal,
} from '@angular/core';
import { ApiService } from '../../core/api/api.service';
import { errorMessage } from '../../core/api/errors';
import { Submission } from '../../core/api/models';
import { AuthService } from '../../core/auth/auth.service';
import { CurrentGroupService } from '../../core/group/current-group.service';
import { ReviewCountService } from '../../core/group/review-count.service';
import { clock, unitShort, weekdayShort } from '../../core/format';
import { AppHeader } from '../../shared/app-header';
import { Avatar } from '../../shared/avatar';
import { Icon } from '../../shared/icon';
import { Spinner } from '../../shared/spinner';

/** Watch the group's videos one by one and vote whether each attempt counts. */
@Component({
  selector: 'app-review',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [AppHeader, Avatar, Icon, Spinner],
  template: `
    <main class="page">
      <app-header [subtitle]="subtitle()" />

      @if (loading()) {
        <app-spinner />
      } @else if (current(); as s) {
        <p class="text-sm text-muted">
          {{ queue().length === 1 ? 'Zadnji video' : 'Još ' + queue().length + ' videa' }}
        </p>
        <article class="card mt-3 overflow-hidden">
          <div class="relative flex h-[380px] items-center justify-center bg-[#2A2724]">
            @if (videoUrl() && !videoFailed()) {
              <video
                [src]="videoUrl()"
                class="size-full object-contain"
                controls
                playsinline
                preload="metadata"
                (error)="videoFailed.set(true)"
              ></video>
            } @else if (videoFailed()) {
              <p class="px-8 text-center text-sm text-white/70">
                Video se ne može učitati. Možda je upload bio prazan ili ga ovaj preglednik ne
                podržava.
              </p>
            } @else {
              <app-spinner />
            }
            @if (s.aiResult !== null) {
              <span
                class="absolute top-3.5 left-3.5 rounded-full px-3 py-1.5 text-[13px] font-bold"
                [class]="
                  s.aiVerdict === 'Pass' ? 'bg-pass-soft text-pass' : 'bg-warn-soft text-warn-ink'
                "
                >Rezultat: {{ s.aiResult }} / {{ s.target }}{{ unit(s) }}</span
              >
            }
          </div>
          <div class="flex items-center gap-3 px-[18px] py-4">
            <app-avatar [userId]="s.userId" [name]="s.username" [size]="40" />
            <div>
              <div class="text-base font-semibold">{{ s.username }}</div>
              <div class="text-[13px] text-muted">{{ meta(s) }}</div>
            </div>
          </div>
        </article>

        <h2 class="mt-4 text-center text-[15px] font-semibold">Vrijedi li ovaj pokušaj?</h2>
        @if (error()) {
          <p class="error-box mt-3" role="alert">{{ error() }}</p>
        }
        <div class="mt-3 grid grid-cols-2 gap-3">
          <button
            type="button"
            class="flex h-16 items-center justify-center gap-2 rounded-[18px] border-2 border-fail bg-card text-base font-bold text-fail"
            [disabled]="voting()"
            (click)="vote(s, false)"
          >
            <app-icon name="thumbsDown" /> Ne vrijedi
          </button>
          <button
            type="button"
            class="flex h-16 items-center justify-center gap-2 rounded-[18px] border-2 border-pass bg-pass text-base font-bold text-white"
            [disabled]="voting()"
            (click)="vote(s, true)"
          >
            <app-icon name="thumbsUp" /> Vrijedi
          </button>
        </div>
        <p class="mt-3 text-center text-xs text-muted">
          Za svaki glas dobivaš bod (najviše 5 tjedno).
        </p>
      } @else {
        <div class="mt-20 flex flex-col items-center gap-3.5 px-6 text-center">
          <div
            class="flex size-[88px] items-center justify-center rounded-full bg-pass-soft text-pass"
          >
            <app-icon name="check" [size]="44" />
          </div>
          <h1 class="text-[26px] font-bold tracking-[-0.02em]">Sve ocijenjeno</h1>
          <p class="text-[15px] leading-relaxed text-muted">
            Javit ćemo ti kad netko iz grupe pošalje novi video.
          </p>
          @if (error()) {
            <p class="error-box" role="alert">{{ error() }}</p>
          }
          <button type="button" class="btn-secondary mt-2 px-6" (click)="load()">Osvježi</button>
        </div>
      }
    </main>
  `,
})
export class Review {
  private readonly api = inject(ApiService);
  private readonly auth = inject(AuthService);
  private readonly groups = inject(CurrentGroupService);
  private readonly reviews = inject(ReviewCountService);

  protected readonly loading = signal(true);
  protected readonly voting = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly queue = signal<Submission[]>([]);
  protected readonly videoUrl = signal<string | null>(null);
  protected readonly videoFailed = signal(false);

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
      await this.loadVideo();
    } catch (e) {
      this.error.set(errorMessage(e));
    } finally {
      this.loading.set(false);
    }
  }

  protected async vote(submission: Submission, isPass: boolean): Promise<void> {
    this.voting.set(true);
    this.error.set(null);
    try {
      await this.api.vote(submission.id, isPass);
      this.queue.update((q) => q.filter((s) => s.id !== submission.id));
      this.reviews.count.set(this.queue().length);
      await this.loadVideo();
    } catch (e) {
      this.error.set(errorMessage(e));
    } finally {
      this.voting.set(false);
    }
  }

  protected unit(s: Submission): string {
    return unitShort(s.unit) === 's' ? ' s' : '';
  }

  protected meta(s: Submission): string {
    const tz = this.auth.timeZone();
    return s.submittedAt ? `${weekdayShort(s.submittedAt, tz)} u ${clock(s.submittedAt, tz)}` : '';
  }

  private async loadVideo(): Promise<void> {
    this.videoUrl.set(null);
    this.videoFailed.set(false);
    const s = this.current();
    if (!s) {
      return;
    }
    try {
      this.videoUrl.set((await this.api.getVideoUrl(s.id)).url);
    } catch {
      this.videoFailed.set(true);
    }
  }
}
