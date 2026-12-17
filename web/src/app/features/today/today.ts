import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  computed,
  effect,
  inject,
  signal,
} from '@angular/core';
import { RouterLink } from '@angular/router';
import { ApiService } from '../../core/api/api.service';
import { errorMessage } from '../../core/api/errors';
import { Challenge, Today as TodayData, WeekDetails, WeekSummary } from '../../core/api/models';
import { AuthService } from '../../core/auth/auth.service';
import { CurrentGroupService } from '../../core/group/current-group.service';
import { ReviewCountService } from '../../core/group/review-count.service';
import {
  challengeUnitWord,
  pluralHr,
  timeLeft,
  weekdayDate,
  weekdayShort,
} from '../../core/format';
import { AppHeader } from '../../shared/app-header';
import { Avatar } from '../../shared/avatar';
import { Icon } from '../../shared/icon';
import { Spinner } from '../../shared/spinner';

type DayState = 'pass' | 'fail' | 'pending' | 'today' | 'missed' | 'future';

interface DayCircle {
  id: number;
  label: string;
  number: number;
  state: DayState;
  title: string;
}

const TIPS: Record<string, string> = {
  PushUp: 'Tijelo ravno od glave do peta, prsa skoro do poda. Kamera bočno.',
  Squat: 'Kukovi ispod razine koljena. Kamera bočno, cijelo tijelo u kadru.',
  Lunge: 'Stražnje koljeno skoro do poda, izmjenjuj noge. Kamera bočno.',
  Crunch: 'Lopatice od poda, bez povlačenja glave rukama. Kamera bočno.',
  JumpingJack: 'Ruke iznad glave, noge šire od ramena. Kamera sprijeda.',
  Burpee: 'Sklek dolje, skok gore s rukama iznad glave. Cijelo tijelo u kadru.',
  Plank: 'Tijelo ravno, bez propadanja kukova. Kamera bočno.',
  Custom: 'Snimi cijelu vježbu tako da grupa jasno vidi svako ponavljanje.',
};

@Component({
  selector: 'app-today',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [AppHeader, Avatar, Icon, RouterLink, Spinner],
  template: `
    <main class="page">
      <app-header [subtitle]="subtitle()" />

      @if (loading() && !today()) {
        <app-spinner />
      } @else if (error()) {
        <p class="error-box mt-4" role="alert">{{ error() }}</p>
        <button type="button" class="btn-secondary mt-3 w-full" (click)="load()">
          Pokušaj ponovo
        </button>
      } @else if (today(); as t) {
        @if (auth.profile()?.emailConfirmed === false) {
          <div class="mb-4 rounded-2xl bg-warn-soft px-4 py-3 text-sm text-warn-ink">
            <b>Potvrdi e-mail</b> da bi mogao/la slati videe.
            <button
              type="button"
              class="ml-1 font-semibold underline"
              [disabled]="resent()"
              (click)="resend()"
            >
              {{ resent() ? 'Link poslan' : 'Pošalji link ponovo' }}
            </button>
          </div>
        }

        @if (days().length > 0) {
          <ol class="flex justify-between pt-1" aria-label="Dani tjedna">
            @for (d of days(); track d.id) {
              <li
                class="flex flex-col items-center gap-1.5"
                [attr.aria-label]="d.label + ': ' + d.title"
              >
                <span
                  class="text-xs font-semibold"
                  [class]="d.state === 'today' ? 'text-brand' : 'text-muted'"
                  >{{ d.label }}</span
                >
                @switch (d.state) {
                  @case ('pass') {
                    <span
                      class="flex size-[38px] items-center justify-center rounded-full bg-pass text-white"
                    >
                      <app-icon name="check" [size]="18" />
                    </span>
                  }
                  @case ('fail') {
                    <span
                      class="flex size-[38px] items-center justify-center rounded-full bg-fail text-white"
                    >
                      <app-icon name="x" [size]="18" />
                    </span>
                  }
                  @case ('pending') {
                    <span
                      class="flex size-[38px] items-center justify-center rounded-full bg-brand-soft text-brand"
                    >
                      <app-icon name="clock" [size]="18" />
                    </span>
                  }
                  @case ('today') {
                    <span
                      class="flex size-[38px] items-center justify-center rounded-full border-2 border-brand text-sm font-bold text-brand"
                      >{{ d.number }}</span
                    >
                  }
                  @case ('missed') {
                    <span
                      class="flex size-[38px] items-center justify-center rounded-full bg-chip text-muted"
                    >
                      <app-icon name="x" [size]="16" />
                    </span>
                  }
                  @default {
                    <span class="size-[38px] rounded-full border border-dashed border-dash"></span>
                  }
                }
              </li>
            }
          </ol>
        }

        @if (t.challenge; as c) {
          <section class="card mt-5 flex flex-col gap-[18px] p-6">
            <div class="flex items-center justify-between">
              <span class="eyebrow text-brand">Današnji izazov</span>
              @if (t.deadlineAt) {
                <span class="text-[13px] text-muted">{{ countdown() }}</span>
              }
            </div>
            <h1 class="text-[64px] leading-none font-bold tracking-[-0.02em]">
              {{ c.target }}<span class="ml-2.5 text-[30px] font-semibold">{{ unitWord(c) }}</span>
            </h1>
            <p class="text-sm leading-relaxed text-muted">{{ tip(c) }}</p>

            @switch (c.mySubmission?.status) {
              @case ('Submitted') {
                <div class="rounded-2xl bg-brand-soft px-4 py-3.5 text-[15px] text-brand-ink">
                  <b>Poslano!</b>
                  @if (
                    c.mySubmission?.aiResult !== null && c.mySubmission?.aiResult !== undefined
                  ) {
                    Rezultat: {{ c.mySubmission?.aiResult }} od {{ c.target }}.
                  }
                  Grupa sad glasa.
                </div>
                <a [routerLink]="['/snimanje', c.id]" class="btn-secondary">Snimi ponovo</a>
              }
              @case ('Finalized') {
                @if (c.mySubmission?.finalVerdict === 'Pass') {
                  <div
                    class="rounded-2xl bg-pass-soft px-4 py-3.5 text-[15px] font-semibold text-pass"
                  >
                    Prolaz! Današnji izazov je odrađen.
                  </div>
                } @else {
                  <div
                    class="rounded-2xl bg-fail-soft px-4 py-3.5 text-[15px] font-semibold text-fail"
                  >
                    Grupa je odlučila da ovaj pokušaj ne vrijedi.
                  </div>
                }
              }
              @default {
                <a [routerLink]="['/snimanje', c.id]" class="btn-primary">
                  <app-icon name="camera" [size]="22" /> Snimi se
                </a>
              }
            }
          </section>
        } @else {
          <section class="card mt-5 flex flex-col gap-3 p-6">
            <span class="eyebrow text-muted">Danas nema izazova</span>
            @if (nextWeek(); as w) {
              <p class="text-[15px] text-ink-2">
                Sljedeći tjedan kreće <b class="text-ink">{{ startLabel(w) }}</b> · plan:
                {{ w.createdBy }}
              </p>
            } @else {
              <p class="text-[15px] text-ink-2">
                Nitko još nije isplanirao tjedan. Složi ga ti, traje minutu.
              </p>
              <a routerLink="/plan" class="btn-primary">Isplaniraj tjedan</a>
            }
          </section>
        }

        @if (t.members.length > 0) {
          <section class="card mt-4 flex flex-col gap-3.5 px-5 py-[18px]">
            <div class="flex justify-between text-sm">
              <span class="font-semibold">Grupa danas</span>
              <span class="text-muted">{{ doneCount() }} od {{ t.members.length }} gotovo</span>
            </div>
            <ul class="grid grid-cols-5 gap-y-3">
              @for (m of t.members; track m.userId) {
                <li class="flex min-w-0 flex-col items-center gap-1.5">
                  <span class="relative">
                    <app-avatar [userId]="m.userId" [name]="m.username" [size]="46" />
                    @if (m.doneToday) {
                      <span
                        class="absolute -right-0.5 -bottom-0.5 flex size-[18px] items-center justify-center rounded-full border-2 border-white bg-pass text-white"
                      >
                        <app-icon name="check" [size]="11" />
                      </span>
                    }
                  </span>
                  <span class="w-full truncate text-center text-xs text-ink-2">
                    {{ m.userId === auth.profile()?.id ? 'Ti' : m.username }}
                    <span class="sr-only">{{ m.doneToday ? '(gotovo)' : '(još nije)' }}</span>
                  </span>
                </li>
              }
            </ul>
          </section>
        }

        @if (reviews.count() > 0) {
          <a
            routerLink="/ocijeni"
            class="mt-4 flex items-center justify-between rounded-2xl bg-brand-soft px-5 py-4 text-[15px] font-semibold text-brand-ink no-underline"
          >
            <span>{{ reviewsLabel() }}</span>
            <span>Ocijeni →</span>
          </a>
        }
      }
    </main>
  `,
})
export class Today {
  protected readonly auth = inject(AuthService);
  protected readonly reviews = inject(ReviewCountService);
  private readonly api = inject(ApiService);
  private readonly groups = inject(CurrentGroupService);

  protected readonly loading = signal(true);
  protected readonly error = signal<string | null>(null);
  protected readonly today = signal<TodayData | null>(null);
  protected readonly week = signal<WeekDetails | null>(null);
  protected readonly nextWeek = signal<WeekSummary | null>(null);
  protected readonly resent = signal(false);
  private readonly now = signal(Date.now());

  private readonly groupTz = computed(
    () => this.groups.current()?.timeZone ?? this.auth.timeZone(),
  );

  protected readonly subtitle = computed(() => {
    const t = this.today();
    if (t?.challenge && t.dayNumber) {
      return `Dan ${t.dayNumber} od 7 · ${weekdayDate(t.challenge.startsAt, this.groupTz())}`;
    }
    return weekdayDate(new Date(this.now()), this.auth.timeZone());
  });

  protected readonly countdown = computed(() => {
    const deadline = this.today()?.deadlineAt;
    return deadline ? timeLeft(deadline, this.now()) : '';
  });

  protected readonly doneCount = computed(
    () => this.today()?.members.filter((m) => m.doneToday).length ?? 0,
  );

  protected readonly reviewsLabel = computed(() => {
    const n = this.reviews.count();
    return `${n} ${pluralHr(n, 'video čeka', 'videa čekaju', 'videa čeka')} tvoju ocjenu`;
  });

  protected readonly days = computed<DayCircle[]>(() => {
    const week = this.week();
    if (!week) {
      return [];
    }
    const todayId = this.today()?.challenge?.id;
    const now = this.now();
    return week.days.map((c) => ({
      id: c.id,
      label: weekdayShort(c.startsAt, this.groupTz()),
      number: c.dayIndex + 1,
      title: `${c.target} ${challengeUnitWord(c)}`,
      state: dayState(c, c.id === todayId, now),
    }));
  });

  constructor() {
    effect(() => {
      if (this.groups.currentId() !== null) {
        void this.load();
      }
    });

    const timer = setInterval(() => this.now.set(Date.now()), 30_000);
    inject(DestroyRef).onDestroy(() => clearInterval(timer));
  }

  async load(): Promise<void> {
    const groupId = this.groups.currentId();
    if (groupId === null) {
      return;
    }
    this.loading.set(true);
    this.error.set(null);
    try {
      const today = await this.api.getToday(groupId);
      const [week, weeks] = await Promise.all([
        today.weekId ? this.api.getWeek(today.weekId) : Promise.resolve(null),
        today.challenge ? Promise.resolve([]) : this.api.getWeeks(groupId),
      ]);
      this.today.set(today);
      this.week.set(week);
      this.nextWeek.set(
        weeks
          .filter((w) => w.status === 'Scheduled')
          .sort((a, b) => Date.parse(a.startsAt) - Date.parse(b.startsAt))[0] ?? null,
      );
      void this.reviews.refresh(groupId);
    } catch (e) {
      this.error.set(errorMessage(e));
    } finally {
      this.loading.set(false);
    }
  }

  protected async resend(): Promise<void> {
    try {
      await this.auth.resendConfirmation();
      this.resent.set(true);
    } catch (e) {
      this.error.set(errorMessage(e));
    }
  }

  protected unitWord(c: Challenge): string {
    return challengeUnitWord(c);
  }

  protected tip(c: Challenge): string {
    return TIPS[c.exerciseType] ?? TIPS['Custom'];
  }

  protected startLabel(w: WeekSummary): string {
    return weekdayDate(w.startsAt, this.groupTz());
  }
}

function dayState(c: Challenge, isToday: boolean, now: number): DayState {
  const s = c.mySubmission;
  if (s?.finalVerdict === 'Pass') return 'pass';
  if (s?.finalVerdict === 'Fail') return 'fail';
  if (s?.status === 'Submitted') return 'pending';
  if (isToday) return 'today';
  return Date.parse(c.endsAt) <= now ? 'missed' : 'future';
}
