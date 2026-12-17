import { ChangeDetectionStrategy, Component, inject, input, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { ApiService } from '../../core/api/api.service';
import { errorMessage, errorStatus } from '../../core/api/errors';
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
            Bok, {{ auth.profile()?.username }}!
          </h1>
          <p class="mt-2 text-[15px] leading-relaxed text-muted">
            Složi grupu i dodaj ekipu: postojeće korisnike po korisničkom imenu, ostale pozovi
            e-mailom. Ako te netko već pozvao, otvori link iz e-maila i uđi u njihovu grupu.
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
        <div class="field">
          <label for="person">Ekipa (nije obavezno)</label>
          <div class="flex gap-2">
            <input
              id="person"
              class="input min-w-0 flex-1"
              type="text"
              name="person"
              placeholder="korisničko ime ili e-mail"
              autocomplete="off"
              autocapitalize="none"
              spellcheck="false"
              [(ngModel)]="person"
              (keydown.enter)="$event.preventDefault(); addPerson()"
            />
            <button
              type="button"
              class="btn-outline shrink-0 px-4"
              aria-label="Dodaj osobu"
              [disabled]="checking() || !person.trim()"
              (click)="addPerson()"
            >
              <app-icon name="plus" [size]="20" />
            </button>
          </div>
          @if (people().length > 0) {
            <ul class="mt-1 flex flex-wrap gap-2">
              @for (p of people(); track p.value) {
                <li
                  class="flex items-center gap-1.5 rounded-full bg-chip py-1 pr-1 pl-3 text-sm font-medium"
                >
                  <app-icon [name]="p.kind === 'invite' ? 'mail' : 'users'" [size]="14" />
                  {{ p.value }}
                  <button
                    type="button"
                    class="flex size-7 items-center justify-center rounded-full text-muted hover:text-fail"
                    [attr.aria-label]="'Makni ' + p.value"
                    (click)="removePerson(p.value)"
                  >
                    <app-icon name="x" [size]="14" />
                  </button>
                </li>
              }
            </ul>
            <p class="text-xs text-muted">
              Korisnici s računom odmah ulaze u grupu, a ostali dobiju pozivnicu e-mailom.
            </p>
          }
        </div>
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
  protected person = '';
  protected readonly people = signal<Person[]>([]);
  protected readonly checking = signal(false);
  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);

  /** An e-mail becomes an invitation; anything else must be an existing username. */
  protected async addPerson(): Promise<void> {
    const value = this.person.trim();
    if (!value || this.checking()) {
      return;
    }
    if (this.people().some((p) => p.value.toLowerCase() === value.toLowerCase())) {
      this.person = '';
      return;
    }
    this.error.set(null);

    if (value.includes('@')) {
      this.people.update((list) => [...list, { kind: 'invite', value: value.toLowerCase() }]);
      this.person = '';
      return;
    }

    this.checking.set(true);
    try {
      const user = await this.api.lookupUser(value);
      if (user.id === this.auth.profile()?.id) {
        this.error.set('Ti si već u grupi.');
      } else {
        this.people.update((list) => [...list, { kind: 'user', value: user.username }]);
        this.person = '';
      }
    } catch (e) {
      this.error.set(
        errorStatus(e) === 404
          ? `Korisnik "${value}" ne postoji. Ako nema račun, upiši njegov e-mail.`
          : errorMessage(e),
      );
    } finally {
      this.checking.set(false);
    }
  }

  protected removePerson(value: string): void {
    this.people.update((list) => list.filter((p) => p.value !== value));
  }

  protected async submit(): Promise<void> {
    this.busy.set(true);
    this.error.set(null);
    try {
      const people = this.people();
      const created = await this.api.createGroup({
        name: this.name.trim(),
        timeZone: browserTimeZone(),
        usernames: people.filter((p) => p.kind === 'user').map((p) => p.value),
        inviteEmails: people.filter((p) => p.kind === 'invite').map((p) => p.value),
      });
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

interface Person {
  kind: 'user' | 'invite';
  value: string;
}
