import {
  ChangeDetectionStrategy,
  Component,
  OnInit,
  computed,
  inject,
  input,
  signal,
} from '@angular/core';
import { RouterLink } from '@angular/router';
import { ApiService } from '../../core/api/api.service';
import { errorMessage } from '../../core/api/errors';
import { WeekDetails, WeekResults, WeekStanding } from '../../core/api/models';
import { AuthService } from '../../core/auth/auth.service';
import { CurrentGroupService } from '../../core/group/current-group.service';
import { points, weekRange, weekdayShort } from '../../core/format';
import { Avatar } from '../../shared/avatar';
import { Icon } from '../../shared/icon';
import { Spinner } from '../../shared/spinner';

interface PodiumPlace {
  standing: WeekStanding;
  height: number;
  first: boolean;
}

@Component({
  selector: 'app-results',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Avatar, Icon, RouterLink, Spinner],
  template: `
    <main class="page">
      <div class="flex items-center gap-3">
        <a routerLink="/poredak" aria-label="Natrag" class="back-btn"
          ><app-icon name="chevronLeft" [size]="20"
        /></a>
        <div>
          <div class="text-xs font-medium text-muted">{{ rangeLabel() }}</div>
          <h1 class="title">Rezultati tjedna</h1>
        </div>
      </div>

      @if (loading()) {
        <app-spinner />
      } @else if (error()) {
        <p class="error-box mt-6" role="alert">{{ error() }}</p>
      } @else if (results(); as r) {
        <div class="mt-7 flex flex-col items-center gap-1.5 text-center">
          <app-icon name="trophy" [size]="40" class="text-brand" />
          <h2 class="text-[28px] font-bold tracking-[-0.02em]">{{ headline() }}</h2>
          <p class="text-sm text-muted">{{ subline() }}</p>
        </div>

        @if (podium().length > 0) {
          <div class="mt-6 flex items-end gap-2.5">
            @for (p of podium(); track p.standing.userId) {
              <div class="flex flex-1 flex-col items-center gap-2">
                <app-avatar
                  [userId]="p.standing.userId"
                  [name]="p.standing.username"
                  [size]="p.first ? 56 : 48"
                />
                <div class="max-w-full truncate text-[15px] font-semibold">
                  {{ nameOf(p.standing) }}
                </div>
                <div class="text-[13px] text-muted">{{ pointsLabel(p.standing.points) }}</div>
                <div
                  class="flex w-full justify-center rounded-t-[14px] pt-3 text-[28px] font-bold tracking-[-0.02em]"
                  [class]="p.first ? 'bg-brand text-white' : 'bg-[#E7E3DC] text-ink-2'"
                  [style.height.px]="p.height"
                >
                  {{ p.standing.rank }}
                </div>
              </div>
            }
          </div>
        }

        <div class="card flex flex-col gap-3.5 !rounded-t-none px-[18px] pt-[18px] pb-5">
          @if (mine(); as me) {
            <div class="flex justify-between text-sm">
              <span class="font-semibold">Tvoj tjedan</span>
              <span class="text-muted"
                >{{ me.passedDays }} prolaza · {{ pointsLabel(me.points) }}</span
              >
            </div>
          }
          @if (myDays().length > 0) {
            <ol class="flex justify-between">
              @for (d of myDays(); track d.label + $index) {
                <li class="flex flex-col items-center gap-1.5">
                  <span class="text-xs font-semibold text-muted">{{ d.label }}</span>
                  @if (d.passed) {
                    <span
                      class="flex size-9 items-center justify-center rounded-full bg-pass text-white"
                    >
                      <app-icon name="check" [size]="16" /><span class="sr-only">prolaz</span>
                    </span>
                  } @else if (d.over) {
                    <span
                      class="flex size-9 items-center justify-center rounded-full bg-chip text-muted"
                    >
                      <app-icon name="x" [size]="16" /><span class="sr-only">bez prolaza</span>
                    </span>
                  } @else {
                    <span class="size-9 rounded-full border border-dashed border-dash"
                      ><span class="sr-only">još nije</span></span
                    >
                  }
                </li>
              }
            </ol>
          }
          @if (rest().length > 0) {
            <ol class="mt-1 flex flex-col border-t border-line pt-2">
              @for (s of rest(); track s.userId) {
                <li class="flex items-center gap-3 py-2">
                  <span class="w-5 text-sm font-bold text-muted">{{ s.rank }}</span>
                  <app-avatar [userId]="s.userId" [name]="s.username" [size]="32" />
                  <span class="flex-1 text-[15px] font-medium">{{ nameOf(s) }}</span>
                  <span class="text-sm text-muted">{{ pointsLabel(s.points) }}</span>
                </li>
              }
            </ol>
          }
        </div>

        <a routerLink="/plan" class="btn-primary mt-6">Isplaniraj sljedeći tjedan</a>
      }
    </main>
  `,
})
export class Results implements OnInit {
  private readonly api = inject(ApiService);
  private readonly auth = inject(AuthService);
  private readonly groups = inject(CurrentGroupService);

  readonly weekId = input.required<string>();

  protected readonly loading = signal(true);
  protected readonly error = signal<string | null>(null);
  protected readonly results = signal<WeekResults | null>(null);
  protected readonly week = signal<WeekDetails | null>(null);

  private readonly tz = computed(() => this.groups.current()?.timeZone ?? this.auth.timeZone());
  private readonly standings = computed(() =>
    [...(this.results()?.standings ?? [])].sort((a, b) => a.rank - b.rank),
  );

  protected readonly mine = computed(
    () => this.standings().find((s) => s.userId === this.auth.profile()?.id) ?? null,
  );
  protected readonly winners = computed(() => this.standings().filter((s) => s.isWinner));

  protected readonly rangeLabel = computed(() => {
    const w = this.week();
    return w ? weekRange(w.startsAt, w.endsAt, this.tz()) : '';
  });

  protected readonly headline = computed(() => {
    if (this.results()?.status !== 'Finished') {
      return 'Tjedan još traje';
    }
    const winners = this.winners();
    if (winners.length === 0) return 'Nitko nije pobijedio';
    if (winners.length > 1) return `Pobjednici: ${winners.map((w) => this.nameOf(w)).join(', ')}`;
    return winners[0].userId === this.auth.profile()?.id
      ? 'Pobijedio/la si!'
      : `${winners[0].username} je pobijedio/la!`;
  });

  protected readonly subline = computed(() => {
    const top = this.standings()[0];
    if (!top) return '';
    return top.passedDays === 7 ? 'Savršen tjedan: 7 od 7 dana' : `${top.passedDays} od 7 dana`;
  });

  /** Second, first, third: the usual podium order. */
  protected readonly podium = computed<PodiumPlace[]>(() => {
    const [first, second, third] = this.standings();
    const places: PodiumPlace[] = [];
    if (second) places.push({ standing: second, height: 90, first: false });
    if (first) places.push({ standing: first, height: 130, first: true });
    if (third) places.push({ standing: third, height: 60, first: false });
    return places;
  });

  protected readonly rest = computed(() => this.standings().slice(3));

  protected readonly myDays = computed(() =>
    (this.week()?.days ?? []).map((c) => ({
      label: weekdayShort(c.startsAt, this.tz()),
      passed: c.mySubmission?.finalVerdict === 'Pass',
      over: Date.parse(c.endsAt) <= Date.now(),
    })),
  );

  async ngOnInit(): Promise<void> {
    const id = Number(this.weekId());
    try {
      const [results, week] = await Promise.all([
        this.api.getWeekResults(id),
        this.api.getWeek(id),
      ]);
      this.results.set(results);
      this.week.set(week);
    } catch (e) {
      this.error.set(errorMessage(e));
    } finally {
      this.loading.set(false);
    }
  }

  protected nameOf(s: WeekStanding): string {
    return s.userId === this.auth.profile()?.id ? 'Ti' : s.username;
  }

  protected pointsLabel(n: number): string {
    return points(n);
  }
}
