import { ChangeDetectionStrategy, Component, inject, input, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { ApiService } from '../../core/api/api.service';
import { errorMessage } from '../../core/api/errors';
import { AuthService, browserTimeZone } from '../../core/auth/auth.service';
import { CurrentGroupService } from '../../core/group/current-group.service';
import { Icon } from '../../shared/icon';

/**
 * Creates a group. As /dobrodosli it is the first screen for someone with no group yet;
 * as /grupa/nova it adds another group.
 */
@Component({
  selector: 'app-new-group',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormsModule, Icon, RouterLink],
  template: `
    <main class="page-plain flex flex-col gap-6">
      @if (welcome()) {
        <div class="title text-brand">Pumpalica</div>
        <div>
          <h1 class="text-[30px] leading-tight font-bold tracking-[-0.02em]">
            Bok, {{ auth.profile()?.nickname }}!
          </h1>
          <p class="mt-2 text-[15px] leading-relaxed text-muted">
            Složi grupu i pozovi ekipu. Ako te netko već pozvao, otvori link iz e-maila i uđi u
            njihovu grupu.
          </p>
        </div>
      } @else {
        <div class="flex items-center gap-3">
          <a routerLink="/grupa" aria-label="Natrag" class="back-btn"
            ><app-icon name="chevronLeft" [size]="20"
          /></a>
          <h1 class="title">Nova grupa</h1>
        </div>
      }

      <form class="flex flex-col gap-3.5" (ngSubmit)="submit()">
        <label class="field"
          >Ime grupe
          <input
            class="input"
            type="text"
            name="name"
            maxlength="60"
            placeholder="npr. Jutarnji sklekovi"
            required
            [(ngModel)]="name"
          />
        </label>
        @if (error()) {
          <p class="error-box" role="alert">{{ error() }}</p>
        }
        <button class="btn-primary mt-2" type="submit" [disabled]="busy() || !name.trim()">
          Napravi grupu
        </button>
      </form>

      @if (welcome()) {
        <button
          type="button"
          class="text-center text-sm font-semibold text-muted"
          (click)="auth.logout()"
        >
          Odjavi se
        </button>
      }
    </main>
  `,
})
export class NewGroup {
  protected readonly auth = inject(AuthService);
  private readonly api = inject(ApiService);
  private readonly groups = inject(CurrentGroupService);
  private readonly router = inject(Router);

  /** Set from the route data. */
  readonly welcome = input(false);

  protected name = '';
  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);

  protected async submit(): Promise<void> {
    this.busy.set(true);
    this.error.set(null);
    try {
      const created = await this.api.createGroup(this.name.trim(), browserTimeZone());
      await this.groups.reload();
      this.groups.select(created.id);
      await this.router.navigateByUrl('/grupa');
    } catch (e) {
      this.error.set(errorMessage(e));
    } finally {
      this.busy.set(false);
    }
  }
}
