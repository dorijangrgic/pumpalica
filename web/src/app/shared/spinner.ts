import { ChangeDetectionStrategy, Component } from '@angular/core';

@Component({
  selector: 'app-spinner',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'flex justify-center py-16', role: 'status' },
  template: `<span
      class="size-8 animate-spin rounded-full border-[3px] border-line-2 border-t-brand"
    ></span>
    <span class="sr-only">Učitavanje…</span>`,
})
export class Spinner {}
