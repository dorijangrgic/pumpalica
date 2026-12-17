/** Production settings. The API address is filled in when the Azure environment is set up. */
export const environment = {
  production: true,
  /** Base URL of the API without a trailing slash; empty means the same origin as the web app. */
  apiBaseUrl: '',
  /** Public VAPID key for Web Push; empty until push notifications are wired up. */
  vapidPublicKey: '',
};
