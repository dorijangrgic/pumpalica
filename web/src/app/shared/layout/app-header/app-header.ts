import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  inject,
  input,
  signal,
} from '@angular/core';
import { RouterLink } from '@angular/router';
import { AuthService } from '@core/auth/auth.service';
import { CurrentGroupService } from '@core/group/current-group.service';
import { Avatar } from '@shared/ui/avatar/avatar';
import { Icon } from '@shared/ui/icon/icon';

/** Top of the main screens: the group name (tap to switch group) and my avatar (tap for profile). */
@Component({
  selector: 'app-header',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Avatar, Icon, RouterLink],
  host: { class: 'relative block', '(document:click)': 'closeOnOutsideClick($event)' },
  templateUrl: './app-header.html',
})
export class AppHeader {
  protected readonly auth = inject(AuthService);
  protected readonly groups = inject(CurrentGroupService);
  private readonly host = inject(ElementRef<HTMLElement>);

  readonly subtitle = input('');
  protected readonly open = signal(false);

  protected pick(groupId: number): void {
    this.groups.select(groupId);
    this.open.set(false);
  }

  protected closeOnOutsideClick(event: MouseEvent): void {
    if (this.open() && !this.host.nativeElement.contains(event.target as Node)) {
      this.open.set(false);
    }
  }
}
