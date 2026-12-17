import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { SwUpdate } from '@angular/service-worker';
import { filter } from 'rxjs';

/** Offers to reload when the service worker has downloaded a new version of the app. */
@Component({
  selector: 'app-update-banner',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (ready()) {
      <div
        class="fixed inset-x-0 top-0 z-50 mx-auto max-w-md px-4"
        style="padding-top: max(env(safe-area-inset-top), 0.75rem)"
      >
        <div
          class="flex items-center justify-between gap-3 rounded-2xl bg-ink px-4 py-3 text-sm text-white shadow-lg"
          role="status"
        >
          <span>Nova verzija Pumpalice je spremna.</span>
          <button type="button" class="font-semibold text-[#FDBA74]" (click)="reload()">
            Osvježi
          </button>
        </div>
      </div>
    }
  `,
})
export class UpdateBanner {
  protected readonly ready = signal(false);

  constructor() {
    const updates = inject(SwUpdate);
    if (updates.isEnabled) {
      updates.versionUpdates
        .pipe(
          filter((e) => e.type === 'VERSION_READY'),
          takeUntilDestroyed(),
        )
        .subscribe(() => this.ready.set(true));
    }
  }

  protected reload(): void {
    document.location.reload();
  }
}
