import { HttpClient, HttpEventType } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { filter, lastValueFrom, map, tap } from 'rxjs';

/** The API's development stub hands out upload links on this host; nothing listens there. */
const FAKE_STORAGE_HOST = 'fake-storage.local';

/** Sends a recorded video straight to Azure Blob Storage with the SAS link the API issued. */
@Injectable({ providedIn: 'root' })
export class VideoUploadService {
  private readonly http = inject(HttpClient);

  async upload(
    uploadUrl: string,
    file: Blob,
    onProgress: (fraction: number) => void,
  ): Promise<void> {
    if (file.size === 0) {
      throw new Error('Video je prazan. Snimi ga ponovo.');
    }
    if (new URL(uploadUrl).hostname === FAKE_STORAGE_HOST) {
      // Local development without Blob: the API treats every video as uploaded.
      onProgress(1);
      return;
    }

    const upload$ = this.http
      .put(uploadUrl, file, {
        headers: { 'x-ms-blob-type': 'BlockBlob', 'Content-Type': file.type || 'video/mp4' },
        reportProgress: true,
        observe: 'events',
      })
      .pipe(
        tap((event) => {
          if (event.type === HttpEventType.UploadProgress && event.total) {
            onProgress(event.loaded / event.total);
          }
        }),
        filter((event) => event.type === HttpEventType.Response),
        map(() => undefined),
      );
    await lastValueFrom(upload$);
    onProgress(1);
  }
}
