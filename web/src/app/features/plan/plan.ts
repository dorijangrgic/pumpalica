import {
  ChangeDetectionStrategy,
  Component,
  OnInit,
  computed,
  inject,
  input,
  signal,
} from '@angular/core';
import { Router } from '@angular/router';
import { ApiService } from '@core/api/api.service';
import { errorMessage } from '@core/api/errors';
import { Exercise, SaveWeekRequest, WeekDetails } from '@core/api/models';
import { AuthService } from '@core/auth/auth.service';
import { DateOption, localDate, upcomingStartDates } from '@core/format';
import { CurrentGroupService } from '@core/group/current-group.service';
import { Spinner } from '@shared/ui/spinner/spinner';

import { DEFAULT_TARGETS, DEFAULT_WEEK, DayRow } from './day-row';
import { PageHeader } from '@shared/ui/page-header/page-header';
import { PlanDayRow } from './plan-day-row/plan-day-row';
import { DeleteWeekButton } from './delete-week-button/delete-week-button';
import { StartDatePicker } from './start-date-picker/start-date-picker';
import { PlanSaveBar } from './plan-save-bar/plan-save-bar';

const WEEKDAYS = ['Ned', 'Pon', 'Uto', 'Sri', 'Čet', 'Pet', 'Sub'];

/** Plan a week: pick the first day from a list, then one exercise and target per day. */
@Component({
  selector: 'app-plan',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [DeleteWeekButton, PageHeader, PlanDayRow, PlanSaveBar, Spinner, StartDatePicker],
  templateUrl: './plan.html',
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

  protected updateRow(i: number, row: DayRow): void {
    this.rows.update((rows) => rows.map((r, j) => (j === i ? row : r)));
  }
}
