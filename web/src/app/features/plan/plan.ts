import {
  ChangeDetectionStrategy,
  Component,
  OnInit,
  computed,
  inject,
  input,
  signal,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { ApiService } from '../../core/api/api.service';
import { errorMessage } from '../../core/api/errors';
import { Exercise, ExerciseType, SaveWeekRequest, WeekDetails } from '../../core/api/models';
import { AuthService } from '../../core/auth/auth.service';
import { CurrentGroupService } from '../../core/group/current-group.service';
import { DateOption, localDate, upcomingStartDates } from '../../core/format';
import { Icon } from '../../shared/icon';
import { Spinner } from '../../shared/spinner';

interface DayRow {
  type: ExerciseType;
  title: string;
  target: number;
}

const DEFAULT_TARGETS: Record<ExerciseType, number> = {
  PushUp: 20,
  Squat: 30,
  Lunge: 20,
  Crunch: 30,
  JumpingJack: 40,
  Burpee: 10,
  Plank: 60,
  Custom: 20,
};

const DEFAULT_WEEK: ExerciseType[] = [
  'PushUp',
  'Plank',
  'Squat',
  'Lunge',
  'Burpee',
  'Crunch',
  'JumpingJack',
];
const WEEKDAYS = ['Ned', 'Pon', 'Uto', 'Sri', 'Čet', 'Pet', 'Sub'];

/** Plan a week: pick the first day from a list, then one exercise and target per day. */
@Component({
  selector: 'app-plan',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormsModule, Icon, RouterLink, Spinner],
  template: `
    <main class="page !pb-48">
      <div class="flex items-center gap-3">
        <a routerLink="/grupa" aria-label="Natrag" class="back-btn"
          ><app-icon name="chevronLeft" [size]="20"
        /></a>
        <div>
          <div class="text-xs font-medium text-muted">{{ groups.current()?.name }}</div>
          <h1 class="title">{{ existing() ? 'Uredi tjedan' : 'Novi tjedan' }}</h1>
        </div>
      </div>

      @if (loading()) {
        <app-spinner />
      } @else {
        <label
          class="mt-[18px] flex items-center justify-between rounded-[14px] border border-line bg-card px-4 py-3 text-sm"
        >
          <span class="text-muted">Početak</span>
          <select
            class="max-w-[60%] appearance-none bg-transparent text-right font-semibold text-ink"
            name="startDate"
            [ngModel]="startDate()"
            (ngModelChange)="startDate.set($event)"
          >
            @for (o of dateOptions(); track o.value) {
              <option [value]="o.value">{{ o.label }}</option>
            }
          </select>
        </label>

        <ol class="mt-3 flex flex-col gap-2">
          @for (row of rows(); track $index; let i = $index) {
            <li
              class="flex flex-col gap-2 rounded-[14px] border border-line bg-card py-2 pr-2 pl-3.5"
            >
              <div class="flex items-center gap-2.5">
                <span class="w-[34px] text-[13px] font-bold text-muted">{{ dayLabels()[i] }}</span>
                <select
                  class="h-10 min-w-0 flex-1 rounded-[10px] border border-line-2 bg-[#FAF9F6] px-2.5 text-sm font-semibold text-ink"
                  [attr.aria-label]="'Vježba za ' + dayLabels()[i]"
                  [ngModel]="row.type"
                  (ngModelChange)="setType(i, $event)"
                >
                  @for (e of exercises(); track e.type) {
                    <option [value]="e.type">{{ e.name }}</option>
                  }
                </select>
                <button
                  type="button"
                  class="flex size-10 items-center justify-center rounded-[10px] border border-line-2 bg-card"
                  [attr.aria-label]="'Smanji za ' + dayLabels()[i]"
                  (click)="adjust(i, -1)"
                >
                  <app-icon name="minus" [size]="18" />
                </button>
                <span class="w-11 text-center text-[17px] font-bold tracking-[-0.02em]"
                  >{{ row.target
                  }}<span class="text-xs font-medium text-muted">{{ unitOf(row.type) }}</span></span
                >
                <button
                  type="button"
                  class="flex size-10 items-center justify-center rounded-[10px] border border-line-2 bg-card"
                  [attr.aria-label]="'Povećaj za ' + dayLabels()[i]"
                  (click)="adjust(i, 1)"
                >
                  <app-icon name="plus" [size]="18" />
                </button>
              </div>
              @if (row.type === 'Custom') {
                <input
                  class="input ml-[44px] h-10 text-sm"
                  type="text"
                  maxlength="80"
                  placeholder="Naziv vježbe, npr. Zgibovi"
                  [attr.aria-label]="'Naziv vježbe za ' + dayLabels()[i]"
                  [ngModel]="row.title"
                  (ngModelChange)="setTitle(i, $event)"
                />
              }
            </li>
          }
        </ol>

        @if (existing()) {
          <button
            type="button"
            class="mt-4 w-full py-2 text-sm font-semibold text-fail"
            (click)="remove()"
          >
            Obriši tjedan
          </button>
        }
      }

      <div
        class="fixed inset-x-0 bottom-0 z-30 border-t border-line bg-paper/95 backdrop-blur"
        style="padding-bottom: max(env(safe-area-inset-bottom), 1.25rem)"
      >
        <div class="mx-auto flex max-w-md flex-col gap-2.5 px-5 pt-3">
          @if (error()) {
            <p class="error-box" role="alert">{{ error() }}</p>
          }
          <p class="text-center text-[13px] text-muted">
            Svi u grupi dobit će obavijest kad objaviš plan.
          </p>
          <div class="grid grid-cols-[auto_1fr] gap-2.5">
            @if (existing()?.status !== 'Scheduled') {
              <button
                type="button"
                class="btn-secondary px-4"
                [disabled]="busy()"
                (click)="save(false)"
              >
                Spremi nacrt
              </button>
            }
            <button
              type="button"
              class="btn-primary"
              [class.col-span-2]="existing()?.status === 'Scheduled'"
              [disabled]="busy() || loading()"
              (click)="save(true)"
            >
              {{ existing()?.status === 'Scheduled' ? 'Spremi promjene' : 'Objavi tjedan' }}
            </button>
          </div>
        </div>
      </div>
    </main>
  `,
})
export class Plan implements OnInit {
  protected readonly groups = inject(CurrentGroupService);
  private readonly api = inject(ApiService);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  /** Set when editing an existing draft or scheduled week. */
  readonly weekId = input<string>();

  protected readonly loading = signal(true);
  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly exercises = signal<Exercise[]>([]);
  protected readonly existing = signal<WeekDetails | null>(null);
  protected readonly dateOptions = signal<DateOption[]>([]);
  protected readonly startDate = signal('');
  protected readonly rows = signal<DayRow[]>([]);

  private readonly tz = computed(() => this.groups.current()?.timeZone ?? this.auth.timeZone());

  protected readonly dayLabels = computed(() => {
    const start = this.startDate();
    if (!start) {
      return [] as string[];
    }
    const [y, m, d] = start.split('-').map(Number);
    return Array.from(
      { length: 7 },
      (_, i) => WEEKDAYS[new Date(Date.UTC(y, m - 1, d + i, 12)).getUTCDay()],
    );
  });

  async ngOnInit(): Promise<void> {
    try {
      await this.groups.ensureLoaded();
      const id = this.weekId();
      const [exercises, week] = await Promise.all([
        this.api.getExercises(),
        id ? this.api.getWeek(Number(id)) : Promise.resolve(null),
      ]);
      this.exercises.set(exercises);

      const options = upcomingStartDates(this.tz());
      if (week) {
        this.existing.set(week);
        const current = localDate(new Date(week.startsAt), this.tz());
        if (!options.some((o) => o.value === current)) {
          options.unshift({ value: current, label: current });
        }
        this.startDate.set(current);
        this.rows.set(
          [...week.days]
            .sort((a, b) => a.dayIndex - b.dayIndex)
            .map((c) => ({
              type: c.exerciseType,
              title: c.exerciseType === 'Custom' ? c.title : '',
              target: c.target,
            })),
        );
      } else {
        // Weeks usually start on Monday; the next one is the default.
        this.startDate.set((options.find((o) => o.label.startsWith('Pon')) ?? options[0]).value);
        this.rows.set(
          DEFAULT_WEEK.map((type) => ({ type, title: '', target: DEFAULT_TARGETS[type] })),
        );
      }
      this.dateOptions.set(options);
    } catch (e) {
      this.error.set(errorMessage(e));
    } finally {
      this.loading.set(false);
    }
  }

  protected unitOf(type: ExerciseType): string {
    return this.exercises().find((e) => e.type === type)?.unit === 'Seconds' ? 's' : '×';
  }

  protected setType(i: number, type: ExerciseType): void {
    this.updateRow(i, { type, target: DEFAULT_TARGETS[type] });
  }

  protected setTitle(i: number, title: string): void {
    this.updateRow(i, { title });
  }

  protected adjust(i: number, direction: number): void {
    const row = this.rows()[i];
    const step = this.unitOf(row.type) === 's' ? 10 : 5;
    this.updateRow(i, { target: Math.max(step, row.target + direction * step) });
  }

  protected async save(publish: boolean): Promise<void> {
    const missingTitle = this.rows().findIndex((r) => r.type === 'Custom' && !r.title.trim());
    if (missingTitle >= 0) {
      this.error.set(`Upiši naziv vlastite vježbe za ${this.dayLabels()[missingTitle]}.`);
      return;
    }

    this.busy.set(true);
    this.error.set(null);
    try {
      const request = this.request();
      const existing = this.existing();
      const groupId = this.groups.currentId()!;
      let week = existing
        ? await this.api.updateWeek(existing.id, request)
        : await this.api.createWeek(groupId, request);
      if (publish && week.status === 'Draft') {
        week = await this.api.publishWeek(week.id);
      }
      await this.router.navigateByUrl('/grupa');
    } catch (e) {
      this.error.set(errorMessage(e));
    } finally {
      this.busy.set(false);
    }
  }

  protected async remove(): Promise<void> {
    const week = this.existing();
    if (!week || !confirm('Obrisati ovaj tjedan?')) {
      return;
    }
    try {
      await this.api.deleteWeek(week.id);
      await this.router.navigateByUrl('/grupa');
    } catch (e) {
      this.error.set(errorMessage(e));
    }
  }

  private request(): SaveWeekRequest {
    return {
      startDate: this.startDate(),
      days: this.rows().map((r, dayIndex) => ({
        dayIndex,
        exerciseType: r.type,
        target: r.target,
        title: r.type === 'Custom' ? r.title.trim() : null,
        unit: null,
      })),
    };
  }

  private updateRow(i: number, patch: Partial<DayRow>): void {
    this.rows.update((rows) => rows.map((r, j) => (j === i ? { ...r, ...patch } : r)));
  }
}
