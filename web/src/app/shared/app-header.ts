import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  inject,
  input,
  signal,
} from '@angular/core';
import { RouterLink } from '@angular/router';
import { AuthService } from '../core/auth/auth.service';
import { CurrentGroupService } from '../core/group/current-group.service';
import { Avatar } from './avatar';
import { Icon } from './icon';

/** Top of the main screens: the group name (tap to switch group) and my avatar (tap for profile). */
@Component({
  selector: 'app-header',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Avatar, Icon, RouterLink],
  host: { class: 'relative block', '(document:click)': 'closeOnOutsideClick($event)' },
  template: `
    <div class="flex items-center justify-between pb-3">
      <button
        type="button"
        class="flex min-w-0 items-center gap-1.5 text-left text-ink"
        [attr.aria-expanded]="open()"
        aria-haspopup="menu"
        (click)="open.set(!open())"
      >
        <span class="min-w-0">
          <span class="block truncate text-xs font-medium text-muted">{{ subtitle() }}</span>
          <span class="title block truncate">{{ groups.current()?.name ?? 'Pumpalica' }}</span>
        </span>
        <app-icon name="chevronDown" [size]="20" />
      </button>
      @if (auth.profile(); as me) {
        <a routerLink="/profil" aria-label="Profil" class="rounded-full">
          <app-avatar [userId]="me.id" [name]="me.username" [size]="40" />
        </a>
      }
    </div>

    @if (open()) {
      <div
        role="menu"
        class="card absolute top-full right-0 left-0 z-30 -mt-1 overflow-hidden p-1.5 shadow-lg"
      >
        @for (group of groups.groups(); track group.id) {
          <button
            type="button"
            role="menuitemradio"
            [attr.aria-checked]="group.id === groups.currentId()"
            class="flex w-full items-center justify-between rounded-xl px-3.5 py-3 text-left hover:bg-chip"
            (click)="pick(group.id)"
          >
            <span>
              <span class="block font-semibold">{{ group.name }}</span>
              <span class="block text-xs text-muted">{{ group.memberCount }} članova</span>
            </span>
            @if (group.id === groups.currentId()) {
              <app-icon name="check" [size]="18" class="text-brand" />
            }
          </button>
        }
        <a
          routerLink="/grupa/nova"
          role="menuitem"
          class="mt-1 flex items-center gap-2 rounded-xl border-t border-line px-3.5 py-3 font-semibold no-underline"
          (click)="open.set(false)"
        >
          <app-icon name="plus" [size]="18" /> Nova grupa
        </a>
      </div>
    }
  `,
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
