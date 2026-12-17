import { Injectable, inject, signal } from '@angular/core';
import { SwPush } from '@angular/service-worker';
import { firstValueFrom } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ApiService } from '../api/api.service';

/** What the profile screen can offer for notifications on this device. */
export type PushState =
  | 'unsupported' // no service worker / Push API, or no VAPID key in this build
  | 'install-first' // iPhone/iPad in Safari: push works only from the app on the home screen
  | 'denied' // the user blocked notifications in the browser settings
  | 'off'
  | 'on';

/**
 * Web Push (VAPID). The browser subscription is linked to the signed-in user on the API;
 * on sign-out the link is removed, so another account on the same device does not get the pushes.
 */
@Injectable({ providedIn: 'root' })
export class PushService {
  private readonly swPush = inject(SwPush);
  private readonly api = inject(ApiService);

  readonly state = signal<PushState>('unsupported');

  async refreshState(): Promise<void> {
    this.state.set(await this.detectState());
  }

  async enable(): Promise<void> {
    const subscription = await this.swPush.requestSubscription({
      serverPublicKey: environment.vapidPublicKey,
    });
    await this.api.subscribePush(subscription.toJSON());
    this.state.set('on');
  }

  async disable(): Promise<void> {
    const subscription = await this.currentSubscription();
    if (subscription) {
      await this.api.unsubscribePush(subscription.endpoint).catch(() => undefined);
      await this.swPush.unsubscribe();
    }
    await this.refreshState();
  }

  /** After sign-in: links this device's existing subscription to the user who is now signed in. */
  async sync(): Promise<void> {
    const subscription = await this.currentSubscription();
    if (subscription && Notification.permission === 'granted') {
      await this.api.subscribePush(subscription.toJSON()).catch(() => undefined);
    }
  }

  /** Before sign-out: this device stops getting the user's pushes but keeps its subscription for the next sign-in. */
  async detach(): Promise<void> {
    const subscription = await this.currentSubscription();
    if (subscription) {
      await this.api.unsubscribePush(subscription.endpoint).catch(() => undefined);
    }
  }

  private async detectState(): Promise<PushState> {
    if (!this.swPush.isEnabled || !environment.vapidPublicKey || !('Notification' in window)) {
      return isIosBrowser() && !isStandalone() ? 'install-first' : 'unsupported';
    }
    if (Notification.permission === 'denied') {
      return 'denied';
    }
    const subscription = await this.currentSubscription();
    return subscription && Notification.permission === 'granted' ? 'on' : 'off';
  }

  private currentSubscription(): Promise<PushSubscription | null> {
    return this.swPush.isEnabled ? firstValueFrom(this.swPush.subscription) : Promise.resolve(null);
  }
}

function isIosBrowser(): boolean {
  const ua = navigator.userAgent;
  // iPadOS reports itself as a Mac; touch support tells them apart.
  return /iPhone|iPad|iPod/.test(ua) || (ua.includes('Macintosh') && navigator.maxTouchPoints > 1);
}

function isStandalone(): boolean {
  return (
    window.matchMedia('(display-mode: standalone)').matches ||
    (navigator as Navigator & { standalone?: boolean }).standalone === true
  );
}
