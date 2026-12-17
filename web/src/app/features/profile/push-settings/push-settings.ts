import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { ApiService } from '@core/api/api.service';
import { errorMessage } from '@core/api/errors';
import { PushService } from '@core/push/push.service';
import { Alert } from '@shared/ui/alert/alert';
import { Icon } from '@shared/ui/icon/icon';

/** Turns push notifications on or off on this device and sends a test push. */
@Component({
  selector: 'app-push-settings',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'card block px-5 py-4' },
  imports: [Alert, Icon],
  templateUrl: './push-settings.html',
})
export class PushSettings implements OnInit {
  protected readonly push = inject(PushService);
  private readonly api = inject(ApiService);

  protected readonly busy = signal(false);
  protected readonly testResult = signal<string | null>(null);
  protected readonly error = signal<string | null>(null);

  ngOnInit(): void {
    void this.push.refreshState();
  }

  protected async enable(): Promise<void> {
    this.busy.set(true);
    this.error.set(null);
    try {
      await this.push.enable();
    } catch (e) {
      await this.push.refreshState();
      this.error.set(errorMessage(e, 'Obavijesti nisu uključene. Provjeri dozvole u pregledniku.'));
    } finally {
      this.busy.set(false);
    }
  }

  protected async disable(): Promise<void> {
    this.busy.set(true);
    try {
      await this.push.disable();
    } finally {
      this.busy.set(false);
    }
  }

  /** Sends a test push to all my devices and shows what the push services answered. */
  protected async test(): Promise<void> {
    this.busy.set(true);
    this.testResult.set(null);
    try {
      // Re-sends this device's subscription first, in case the server lost or moved it.
      await this.push.sync();
      const r = await this.api.testPush();
      if (r.devices === 0) {
        this.testResult.set(
          'Server nema nijednu tvoju pretplatu. Isključi pa ponovno uključi obavijesti.',
        );
      } else if (r.errors.length === 0) {
        this.testResult.set(
          `Poslano na ${r.sent} ${r.sent === 1 ? 'uređaj' : 'uređaja'}. Obavijest bi trebala stići za par sekundi.`,
        );
      } else {
        this.testResult.set(`Poslano: ${r.sent}/${r.devices}. Greške: ${r.errors.join('; ')}`);
      }
    } catch (e) {
      this.testResult.set(errorMessage(e, 'Probna obavijest nije poslana.'));
    } finally {
      this.busy.set(false);
    }
  }
}
