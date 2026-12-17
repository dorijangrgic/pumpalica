import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { AuthService } from '@core/auth/auth.service';
import { PushService } from '@core/push/push.service';
import { UpdateBanner } from '@shared/layout/update-banner/update-banner';

@Component({
  selector: 'app-root',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterOutlet, UpdateBanner],
  templateUrl: './app.html',
})
export class App {
  constructor() {
    // Keeps the API's copy of this device's push subscription current (browsers rotate them).
    if (inject(AuthService).isLoggedIn()) {
      void inject(PushService).sync();
    }
  }
}
