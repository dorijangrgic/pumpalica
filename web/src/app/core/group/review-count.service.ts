import { Injectable, inject, signal } from '@angular/core';
import { ApiService } from '@core/api/api.service';

/** How many videos in the current group still wait for my vote; shown as a badge in the navigation. */
@Injectable({ providedIn: 'root' })
export class ReviewCountService {
  private readonly api = inject(ApiService);
  readonly count = signal(0);

  async refresh(groupId: number | null): Promise<void> {
    if (groupId === null) {
      this.count.set(0);
      return;
    }
    try {
      this.count.set((await this.api.getToReview(groupId)).length);
    } catch {
      // The badge is a hint only; the review screen shows real errors.
    }
  }
}
