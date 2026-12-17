import { ChangeDetectionStrategy, Component, effect, inject } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { CurrentGroupService } from '@core/group/current-group.service';
import { ReviewCountService } from '@core/group/review-count.service';
import { Icon, IconName } from '@shared/ui/icon/icon';

interface Tab {
  path: string;
  label: string;
  icon: IconName;
}

/** Main screens with the bottom navigation. */
@Component({
  selector: 'app-shell',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Icon, RouterLink, RouterLinkActive, RouterOutlet],
  templateUrl: './shell.html',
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
