import { ExerciseType } from '@core/api/models';

/** One day of the week being planned. */
export interface DayRow {
  type: ExerciseType;
  /** Name of a custom exercise; empty for the others. */
  title: string;
  target: number;
}

export const DEFAULT_TARGETS: Record<ExerciseType, number> = {
  PushUp: 20,
  Squat: 30,
  Lunge: 20,
  Crunch: 30,
  JumpingJack: 40,
  Burpee: 10,
  Plank: 60,
  Custom: 20,
};

/** The exercises a new week starts with, Monday to Sunday. */
export const DEFAULT_WEEK: ExerciseType[] = [
  'PushUp',
  'Plank',
  'Squat',
  'Lunge',
  'Burpee',
  'Crunch',
  'JumpingJack',
];
