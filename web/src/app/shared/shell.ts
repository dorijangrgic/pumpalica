import { ChangeDetectionStrategy, Component, effect, inject } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { CurrentGroupService } from '../core/group/current-group.service';
import { ReviewCountService } from '../core/group/review-count.service';
import { Icon, IconName } from './icon';

interface Tab {
  path: string;
  label: string;
  icon: IconName;
}

/** Main screens with the bottom navigation. */
@Component({
  selector: 'app-shell',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterOutlet, RouterLink, RouterLinkActive, Icon],
  template: `
    <router-outlet />
    <nav
      aria-label="Glavna navigacija"
      class="fixed inset-x-0 bottom-0 z-20 border-t border-[#E7E5E0] bg-card"
      style="padding-bottom: max(env(safe-area-inset-bottom), 0.5rem)"
    >
      <div class="mx-auto flex max-w-md px-2 pt-2">
        @for (tab of tabs; track tab.path) {
          <a
            [routerLink]="tab.path"
            routerLinkActive="!text-brand font-semibold"
            ariaCurrentWhenActive="page"
            class="relative flex flex-1 flex-col items-center gap-1 py-1 text-xs font-medium text-muted no-underline"
          >
            @if (tab.path === '/ocijeni' && reviews.count() > 0) {
              <span
                class="absolute -top-0.5 left-[54%] flex h-[18px] min-w-[18px] items-center justify-center rounded-full bg-brand px-1 text-[11px] font-bold text-white"
                >{{ reviews.count() }}<span class="sr-only"> za ocijeniti</span></span
              >
            }
            <app-icon [name]="tab.icon" />
            <span>{{ tab.label }}</span>
          </a>
        }
      </div>
    </nav>
  `,
})
export class Shell {
  protected readonly reviews = inject(ReviewCountService);
  private readonly groups = inject(CurrentGroupService);

  protected readonly tabs: Tab[] = [
    { path: '/danas', label: 'Danas', icon: 'calendar' },
    { path: '/ocijeni', label: 'Ocijeni', icon: 'thumbsUp' },
    { path: '/poredak', label: 'Poredak', icon: 'chart' },
    { path: '/grupa', label: 'Grupa', icon: 'users' },
  ];

  constructor() {
    effect(() => void this.reviews.refresh(this.groups.currentId()));
  }
}
