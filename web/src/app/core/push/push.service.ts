import { Injectable, inject } from '@angular/core';
import { SwPush } from '@angular/service-worker';
import { firstValueFrom } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ApiService } from '../api/api.service';

/**
 * Web Push (VAPID). Ready on the client; it switches on once the API has VAPID keys and
 * environment.vapidPublicKey is set. iOS delivers push only to the app added to the home screen.
 */
@Injectable({ providedIn: 'root' })
export class PushService {
  private readonly swPush = inject(SwPush);
  private readonly api = inject(ApiService);

  get available(): boolean {
    return this.swPush.isEnabled && environment.vapidPublicKey.length > 0;
  }

  async enable(): Promise<void> {
    const subscription = await this.swPush.requestSubscription({
      serverPublicKey: environment.vapidPublicKey,
    });
    await this.api.subscribePush(subscription.toJSON());
  }

  async disable(): Promise<void> {
    const subscription = await firstValueFrom(this.swPush.subscription);
    if (subscription) {
      await this.api.unsubscribePush(subscription.endpoint);
      await this.swPush.unsubscribe();
    }
  }
}
