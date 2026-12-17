import { Challenge, ExerciseType, ExerciseUnit } from '@core/api/models';

/** Croatian plural: 1 bod, 2 boda, 5 bodova (21 bod, 22 boda, 25 bodova; 11–14 take "many"). */
export function pluralHr(n: number, one: string, few: string, many: string): string {
  const mod10 = Math.abs(n) % 10;
  const mod100 = Math.abs(n) % 100;
  if (mod10 === 1 && mod100 !== 11) return one;
  if (mod10 >= 2 && mod10 <= 4 && (mod100 < 12 || mod100 > 14)) return few;
  return many;
}

export const points = (n: number) => `${n} ${pluralHr(n, 'bod', 'boda', 'bodova')}`;

const EXERCISE_FORMS: Partial<Record<ExerciseType, [string, string, string]>> = {
  PushUp: ['sklek', 'skleka', 'sklekova'],
  Squat: ['čučanj', 'čučnja', 'čučnjeva'],
  Lunge: ['iskorak', 'iskoraka', 'iskoraka'],
  Crunch: ['trbušnjak', 'trbušnjaka', 'trbušnjaka'],
  JumpingJack: ['pajac', 'pajaca', 'pajaca'],
  Burpee: ['burpee', 'burpeeja', 'burpeeja'],
};

/** "40 čučnjeva" or "60 s plank": the target with the exercise in the right form. */
export function challengeLabel(
  c: Pick<Challenge, 'exerciseType' | 'title' | 'target' | 'unit'>,
): string {
  return `${c.target} ${challengeUnitWord(c)}`;
}

/** The part after the number: "čučnjeva", "s plank", "× Moja vježba". */
export function challengeUnitWord(
  c: Pick<Challenge, 'exerciseType' | 'title' | 'target' | 'unit'>,
): string {
  if (c.unit === 'Seconds') {
    return `s ${c.title.toLowerCase()}`;
  }
  const forms = EXERCISE_FORMS[c.exerciseType];
  return forms ? pluralHr(c.target, ...forms) : `× ${c.title}`;
}

export const unitShort = (unit: ExerciseUnit) => (unit === 'Seconds' ? 's' : '×');

function parts(
  date: Date,
  timeZone: string,
  options: Intl.DateTimeFormatOptions,
): Record<string, string> {
  const result: Record<string, string> = {};
  for (const p of new Intl.DateTimeFormat('hr-HR', { timeZone, ...options }).formatToParts(date)) {
    result[p.type] = p.value;
  }
  return result;
}

const WEEKDAYS = ['Ned', 'Pon', 'Uto', 'Sri', 'Čet', 'Pet', 'Sub'];

/** "Pon" for the day the instant falls on in the given zone. */
export function weekdayShort(iso: string | Date, timeZone: string): string {
  const { year, month, day } = parts(new Date(iso), timeZone, {
    year: 'numeric',
    month: 'numeric',
    day: 'numeric',
  });
  return WEEKDAYS[new Date(Date.UTC(+year, +month - 1, +day)).getUTCDay()];
}

/** "21. 12." */
export function dayMonth(iso: string | Date, timeZone: string): string {
  const { month, day } = parts(new Date(iso), timeZone, { month: 'numeric', day: 'numeric' });
  return `${+day}. ${+month}.`;
}

/** "Pon, 21. 12." */
export function weekdayDate(iso: string | Date, timeZone: string): string {
  return `${weekdayShort(iso, timeZone)}, ${dayMonth(iso, timeZone)}`;
}

/** "21. – 27. 12." for a week whose end is exclusive (midnight after the last day). */
export function weekRange(startIso: string, endIso: string, timeZone: string): string {
  const lastDay = new Date(Date.parse(endIso) - 1);
  return `${dayMonth(startIso, timeZone)} – ${dayMonth(lastDay, timeZone)}`;
}

/** "14:05" */
export function clock(iso: string, timeZone: string): string {
  const { hour, minute } = parts(new Date(iso), timeZone, {
    hour: '2-digit',
    minute: '2-digit',
    hourCycle: 'h23',
  });
  return `${hour}:${minute}`;
}

/** "još 9 h 12 min" until the given instant. */
export function timeLeft(iso: string, now = Date.now()): string {
  const minutes = Math.max(0, Math.floor((Date.parse(iso) - now) / 60_000));
  const h = Math.floor(minutes / 60);
  const m = minutes % 60;
  return h > 0 ? `još ${h} h ${m} min` : `još ${m} min`;
}

/** "yyyy-MM-dd" of the calendar day the instant falls on in the zone. */
export function localDate(date: Date, timeZone: string): string {
  const { year, month, day } = parts(date, timeZone, {
    year: 'numeric',
    month: '2-digit',
    day: '2-digit',
  });
  return `${year}-${month}-${day}`;
}

export interface DateOption {
  value: string;
  label: string;
}

/**
 * Days a new week can start on, in the group's calendar: from today on.
 * A week that starts today begins as soon as it is published.
 * The user only picks from this list and never types a date.
 */
export function upcomingStartDates(timeZone: string, count = 21, now = new Date()): DateOption[] {
  const today = localDate(now, timeZone);
  const [y, m, d] = today.split('-').map(Number);
  const options: DateOption[] = [];
  for (let i = 0; i < count; i++) {
    // Noon UTC keeps the calendar day stable whatever the zone's offset.
    const date = new Date(Date.UTC(y, m - 1, d + i, 12));
    const value = date.toISOString().slice(0, 10);
    options.push({
      value,
      label: `${i === 0 ? 'Danas, ' : ''}${WEEKDAYS[date.getUTCDay()]}, ${date.getUTCDate()}. ${date.getUTCMonth() + 1}.`,
    });
  }
  return options;
}

/** Background and text colour for a member's avatar, stable per user. */
const AVATAR_COLOURS: [string, string][] = [
  ['#FDE68A', '#78350F'],
  ['#BFDBFE', '#1E3A8A'],
  ['#DDD6FE', '#4C1D95'],
  ['#BBF7D0', '#14532D'],
  ['#FED7AA', '#7C2D12'],
  ['#FBCFE8', '#831843'],
  ['#A5F3FC', '#164E63'],
  ['#E7E5E4', '#292524'],
];

export function avatarColours(userId: number): [string, string] {
  return AVATAR_COLOURS[Math.abs(userId) % AVATAR_COLOURS.length];
}
