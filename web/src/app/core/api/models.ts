// Shapes of the Pumpalica API (api/src/Pumpalica.Application/Features/*/…Contracts.cs).
// Enums arrive as strings. Times arrive as ISO strings with the user's offset, e.g. 2026-12-18T00:00:00+01:00.

export type GroupRole = 'Admin' | 'Member';
export type WeekStatus = 'Draft' | 'Scheduled' | 'Active' | 'Finished';
export type ExerciseType =
  'PushUp' | 'Squat' | 'Lunge' | 'Crunch' | 'JumpingJack' | 'Burpee' | 'Plank' | 'Custom';
export type ExerciseUnit = 'Reps' | 'Seconds';
export type SubmissionStatus = 'AwaitingUpload' | 'Submitted' | 'Finalized';
export type Verdict = 'Pass' | 'Fail';
export type LeaderboardPeriod = 'Week' | 'Month' | 'AllTime';

// Auth
export interface AuthResponse {
  accessToken: string;
  accessTokenExpiresAt: string;
  refreshToken: string;
  refreshTokenExpiresAt: string;
}

export interface RegisterRequest {
  email: string;
  username: string;
  password: string;
  timeZone: string | null;
}

export interface LoginRequest {
  /** E-mail or username. */
  login: string;
  password: string;
}

// Users
export interface UserProfile {
  id: number;
  email: string;
  username: string;
  emailConfirmed: boolean;
  timeZone: string;
  /** "HH:mm:ss" in the user's own time zone. */
  reminderTime: string;
}

export interface UpdateProfileRequest {
  username?: string | null;
  timeZone?: string | null;
  reminderTime?: string | null;
}

export interface UserLookup {
  id: number;
  username: string;
}

// Groups
export interface CreateGroupRequest {
  name: string;
  timeZone: string;
  /** Existing users, added to the group right away. */
  usernames?: string[];
  /** People who get an e-mail invitation and join later. */
  inviteEmails?: string[];
}

export interface GroupSummary {
  id: number;
  name: string;
  timeZone: string;
  myRole: GroupRole;
  memberCount: number;
}

export interface GroupMember {
  userId: number;
  username: string;
  role: GroupRole;
  joinedAt: string;
}

export interface GroupDetails {
  id: number;
  name: string;
  timeZone: string;
  myRole: GroupRole;
  members: GroupMember[];
}

// Invitations
export interface Invitation {
  id: number;
  email: string;
  invitedBy: string;
  createdAt: string;
  expiresAt: string;
}

export interface InvitationPreview {
  groupName: string;
  invitedBy: string;
  email: string;
  hasAccount: boolean;
  expiresAt: string;
}

export interface AcceptInvitationResponse {
  groupId: number;
  groupName: string;
}

// Weeks
export interface Exercise {
  type: ExerciseType;
  name: string;
  unit: ExerciseUnit;
  supportsAi: boolean;
}

export interface ChallengeInput {
  dayIndex: number;
  exerciseType: ExerciseType;
  target: number;
  title: string | null;
  unit: ExerciseUnit | null;
}

export interface SaveWeekRequest {
  /** "yyyy-MM-dd", a calendar day of the group. */
  startDate: string;
  days: ChallengeInput[];
}

export interface MySubmission {
  id: number;
  status: SubmissionStatus;
  aiResult: number | null;
  aiVerdict: Verdict | null;
  finalVerdict: Verdict | null;
}

export interface Challenge {
  id: number;
  dayIndex: number;
  startsAt: string;
  endsAt: string;
  exerciseType: ExerciseType;
  title: string;
  target: number;
  unit: ExerciseUnit;
  mySubmission: MySubmission | null;
}

export interface WeekSummary {
  id: number;
  startsAt: string;
  endsAt: string;
  status: WeekStatus;
  createdById: number;
  createdBy: string;
}

export interface WeekDetails extends WeekSummary {
  groupId: number;
  days: Challenge[];
}

export interface MemberToday {
  userId: number;
  username: string;
  doneToday: boolean;
}

export interface Today {
  deadlineAt: string | null;
  weekId: number | null;
  dayNumber: number | null;
  challenge: Challenge | null;
  members: MemberToday[];
}

export interface WeekStanding {
  userId: number;
  username: string;
  points: number;
  passedDays: number;
  rank: number;
  isWinner: boolean;
}

export interface WeekResults {
  weekId: number;
  status: WeekStatus;
  standings: WeekStanding[];
}

// Submissions
export interface UploadTicket {
  submissionId: number;
  videoId: string;
  uploadUrl: string;
  uploadUrlExpiresAt: string;
}

export interface ConfirmSubmissionRequest {
  videoId: string;
  aiResult: number | null;
  aiDetails: string | null;
}

export interface Submission {
  id: number;
  challengeId: number;
  userId: number;
  username: string;
  challengeStartsAt: string;
  title: string;
  target: number;
  unit: ExerciseUnit;
  status: SubmissionStatus;
  submittedAt: string | null;
  aiResult: number | null;
  aiVerdict: Verdict | null;
  finalVerdict: Verdict | null;
  passVotes: number;
  failVotes: number;
  myVote: boolean | null;
  votingClosesAt: string;
}

export interface VideoUrl {
  url: string;
  expiresAt: string;
}

// Leaderboards
export interface LeaderboardEntry {
  rank: number;
  userId: number;
  username: string;
  points: number;
  weeksWon: number;
  streak: number;
}

export interface Leaderboard {
  period: LeaderboardPeriod;
  from: string | null;
  to: string | null;
  entries: LeaderboardEntry[];
}

// Errors (RFC 7807 ProblemDetails with the API's `code`)
export interface ProblemDetails {
  title?: string;
  status?: number;
  detail?: string;
  code?: string;
  errors?: Record<string, string[]>;
}

/** What the push services answered to a test push (one entry per device). */
export interface TestPushResponse {
  devices: number;
  sent: number;
  removed: number;
  errors: string[];
}
