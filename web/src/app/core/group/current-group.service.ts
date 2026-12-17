import { Injectable, computed, effect, inject, signal } from '@angular/core';
import { ApiService } from '@core/api/api.service';
import { GroupSummary } from '@core/api/models';
import { AuthService } from '@core/auth/auth.service';

const STORAGE_KEY = 'pumpalica.group';

/** The user's groups and the one the app is showing; the choice survives reloads. */
@Injectable({ providedIn: 'root' })
export class CurrentGroupService {
  private readonly api = inject(ApiService);
  private readonly auth = inject(AuthService);

  private loaded: Promise<void> | null = null;
  private readonly selectedId = signal<number | null>(readSelected());

  readonly groups = signal<GroupSummary[]>([]);
  readonly current = computed(() => {
    const groups = this.groups();
    return groups.find((g) => g.id === this.selectedId()) ?? groups[0] ?? null;
  });
  readonly currentId = computed(() => this.current()?.id ?? null);
  readonly isAdmin = computed(() => this.current()?.myRole === 'Admin');

  constructor() {
    // Another account on the same device must not inherit the previous user's groups.
    effect(() => {
      if (!this.auth.isLoggedIn()) {
        this.groups.set([]);
        this.loaded = null;
      }
    });
  }

  ensureLoaded(): Promise<void> {
    this.loaded ??= this.reload().catch((error) => {
      this.loaded = null;
      throw error;
    });
    return this.loaded;
  }

  async reload(): Promise<void> {
    this.groups.set(await this.api.getGroups());
  }

  select(groupId: number): void {
    this.selectedId.set(groupId);
    localStorage.setItem(STORAGE_KEY, String(groupId));
  }
}

function readSelected(): number | null {
  const raw = localStorage.getItem(STORAGE_KEY);
  return raw ? Number(raw) : null;
}
