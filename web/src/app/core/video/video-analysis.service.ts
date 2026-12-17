import { Injectable } from '@angular/core';
import { Challenge } from '@core/api/models';

export interface VideoAnalysis {
  /** Reps (or seconds) counted on the device. */
  result: number;
  /** Raw analysis as JSON, stored by the API for later checks. */
  details: string | null;
}

/**
 * On-device AI check of a recording (MediaPipe pose detection).
 * Not built yet: returns null, and the recording screen asks the user for the count instead.
 */
@Injectable({ providedIn: 'root' })
export class VideoAnalysisService {
  readonly available = false;

  async analyze(_video: Blob, _challenge: Challenge): Promise<VideoAnalysis | null> {
    return null;
  }
}
