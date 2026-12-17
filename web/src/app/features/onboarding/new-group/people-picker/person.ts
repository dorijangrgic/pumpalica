/** Someone to put in a new group: an existing user by username, or an e-mail to invite. */
export interface Person {
  kind: 'user' | 'invite';
  value: string;
}
