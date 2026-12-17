namespace Pumpalica.Api.Domain.Enums;

public enum GroupRole { Admin, Member }

public enum WeekStatus { Draft, Scheduled, Active, Finished }

public enum ExerciseType { PushUp, Squat, Lunge, Crunch, JumpingJack, Burpee, Plank, Custom }

public enum ExerciseUnit { Reps, Seconds }

public enum SubmissionStatus { AwaitingUpload, Submitted, Finalized }

public enum Verdict { Pass, Fail }

public enum PointReason { Pass, OverTargetBonus, PerfectWeek, Vote }

public enum UserTokenPurpose { EmailConfirmation, PasswordReset }

public enum LeaderboardPeriod { Week, Month, AllTime }
