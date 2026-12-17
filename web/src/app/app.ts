import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { AuthService } from './core/auth/auth.service';
import { PushService } from './core/push/push.service';
import { UpdateBanner } from './shared/update-banner';

@Component({
  selector: 'app-root',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterOutlet, UpdateBanner],
  template: `<router-outlet /><app-update-banner />`,
})
export class App {
  constructor() {
    // Keeps the API's copy of this device's push subscription current (browsers rotate them).
    if (inject(AuthService).isLoggedIn()) {
      void inject(PushService).sync();
    }
  }
}
