import { ChangeDetectionStrategy, Component } from '@angular/core';

@Component({
  selector: 'app-spinner',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'flex justify-center py-16', role: 'status' },
  templateUrl: './spinner.html',
})
export class Spinner {}
