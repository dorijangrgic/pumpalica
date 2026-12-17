import { ChangeDetectionStrategy, Component, output } from '@angular/core';
import { Icon } from '@shared/ui/icon/icon';

/** Record a new video with the camera or pick one from the gallery. */
@Component({
  selector: 'app-video-picker',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'flex flex-col gap-3' },
  imports: [Icon],
  templateUrl: './video-picker.html',
})
export class VideoPicker {
  /** A video with content was picked. */
  readonly picked = output<File>();
  /** The picked file was empty. */
  readonly failed = output<string>();

  protected async onFile(event: Event): Promise<void> {
    const inputEl = event.target as HTMLInputElement;
    const picked = inputEl.files?.[0];
    if (!picked) {
      return;
    }
    // iOS Safari drops the picked file's data once the input is cleared, and the upload then sends 0 bytes.
    // Copy it into memory first.
    let file: File;
    try {
      file = new File([await picked.arrayBuffer()], picked.name, { type: picked.type });
    } finally {
      inputEl.value = '';
    }
    if (file.size === 0) {
      this.failed.emit('Video je prazan. Snimi ga ponovo ili odaberi drugi.');
      return;
    }
    this.picked.emit(file);
  }
}
