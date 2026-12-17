import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom, Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  AcceptInvitationResponse,
  ConfirmSubmissionRequest,
  CreateGroupRequest,
  Exercise,
  GroupDetails,
  GroupSummary,
  Invitation,
  InvitationPreview,
  Leaderboard,
  LeaderboardPeriod,
  SaveWeekRequest,
  Submission,
  TestPushResponse,
  Today,
  UpdateProfileRequest,
  UploadTicket,
  UserLookup,
  UserProfile,
  VideoUrl,
  WeekDetails,
  WeekResults,
  WeekSummary,
} from './models';

/** Typed calls to the Pumpalica API. Auth calls live in AuthService because they manage tokens. */
@Injectable({ providedIn: 'root' })
export class ApiService {
  private readonly http = inject(HttpClient);
  private readonly base = `${environment.apiBaseUrl}/api`;

  // Users
  getProfile = () => this.get<UserProfile>('/users/me');
  updateProfile = (body: UpdateProfileRequest) =>
    this.send<UserProfile>(this.http.patch<UserProfile>(this.url('/users/me'), body));

  // Groups
  getGroups = () => this.get<GroupSummary[]>('/groups');
  getGroup = (groupId: number) => this.get<GroupDetails>(`/groups/${groupId}`);
  lookupUser = (username: string) =>
    this.get<UserLookup>(`/users/lookup?username=${encodeURIComponent(username)}`);
  createGroup = (body: CreateGroupRequest) => this.post<GroupDetails>('/groups', body);
  addMembers = (groupId: number, usernames: string[]) =>
    this.post<GroupDetails>(`/groups/${groupId}/members`, { usernames });
  updateGroup = (groupId: number, body: { name?: string; timeZone?: string }) =>
    this.send<GroupDetails>(this.http.patch<GroupDetails>(this.url(`/groups/${groupId}`), body));
  deleteGroup = (groupId: number) =>
    this.send(this.http.delete<void>(this.url(`/groups/${groupId}`)));
  removeMember = (groupId: number, userId: number) =>
    this.send(this.http.delete<void>(this.url(`/groups/${groupId}/members/${userId}`)));

  // Invitations
  invite = (groupId: number, email: string) =>
    this.post<Invitation>(`/groups/${groupId}/invitations`, { email });
  getPendingInvitations = (groupId: number) =>
    this.get<Invitation[]>(`/groups/${groupId}/invitations`);
  previewInvitation = (token: string) =>
    this.get<InvitationPreview>(`/invitations/${encodeURIComponent(token)}`);
  acceptInvitation = (token: string) =>
    this.post<AcceptInvitationResponse>(`/invitations/${encodeURIComponent(token)}/accept`, {});

  // Weeks
  getExercises = () => this.get<Exercise[]>('/exercises');
  getWeeks = (groupId: number) => this.get<WeekSummary[]>(`/groups/${groupId}/weeks`);
  getToday = (groupId: number) => this.get<Today>(`/groups/${groupId}/today`);
  getWeek = (weekId: number) => this.get<WeekDetails>(`/weeks/${weekId}`);
  createWeek = (groupId: number, body: SaveWeekRequest) =>
    this.post<WeekDetails>(`/groups/${groupId}/weeks`, body);
  updateWeek = (weekId: number, body: SaveWeekRequest) =>
    this.send<WeekDetails>(this.http.put<WeekDetails>(this.url(`/weeks/${weekId}`), body));
  publishWeek = (weekId: number) => this.post<WeekDetails>(`/weeks/${weekId}/publish`, {});
  deleteWeek = (weekId: number) => this.send(this.http.delete<void>(this.url(`/weeks/${weekId}`)));
  getWeekResults = (weekId: number) => this.get<WeekResults>(`/weeks/${weekId}/results`);

  // Submissions
  startUpload = (challengeId: number) =>
    this.post<UploadTicket>(`/challenges/${challengeId}/submissions`, {});
  confirmSubmission = (submissionId: number, body: ConfirmSubmissionRequest) =>
    this.post<Submission>(`/submissions/${submissionId}/confirm`, body);
  getSubmission = (submissionId: number) => this.get<Submission>(`/submissions/${submissionId}`);
  getVideoUrl = (submissionId: number) =>
    this.get<VideoUrl>(`/submissions/${submissionId}/video-url`);
  vote = (submissionId: number, isPass: boolean) =>
    this.send<Submission>(
      this.http.put<Submission>(this.url(`/submissions/${submissionId}/vote`), { isPass }),
    );
  getToReview = (groupId: number) =>
    this.get<Submission[]>(`/groups/${groupId}/submissions/to-review`);

  // Leaderboards
  getLeaderboard = (groupId: number, period: LeaderboardPeriod) =>
    this.send(
      this.http.get<Leaderboard>(this.url(`/groups/${groupId}/leaderboard`), {
        params: new HttpParams().set('period', period),
      }),
    );

  // Push
  subscribePush = (subscription: PushSubscriptionJSON) =>
    this.post<void>('/push/subscriptions', subscription);
  unsubscribePush = (endpoint: string) =>
    this.post<void>('/push/subscriptions/remove', { endpoint });
  testPush = () => this.post<TestPushResponse>('/push/test', {});

  private url(path: string): string {
    return `${this.base}${path}`;
  }

  private get<T>(path: string): Promise<T> {
    return this.send(this.http.get<T>(this.url(path)));
  }

  private post<T>(path: string, body: unknown): Promise<T> {
    return this.send(this.http.post<T>(this.url(path), body));
  }

  private send<T>(request: Observable<T>): Promise<T> {
    return firstValueFrom(request);
  }
}
