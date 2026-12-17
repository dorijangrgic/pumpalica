import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

/** A progress bar with the percentage while the video uploads. */
@Component({
  selector: 'app-upload-progress',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'flex flex-col gap-2 py-2', role: 'status' },
  templateUrl: './upload-progress.html',
})
export class UploadProgress {
  /** 0 to 1. */
  readonly progress = input.required<number>();

  protected readonly percent = computed(() => Math.round(this.progress() * 100));
}
