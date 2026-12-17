/** Only in-app paths, so a crafted link cannot send the user elsewhere after login. */
export function safeReturnUrl(url: string | undefined): string {
  return url && url.startsWith('/') && !url.startsWith('//') ? url : '/danas';
}
