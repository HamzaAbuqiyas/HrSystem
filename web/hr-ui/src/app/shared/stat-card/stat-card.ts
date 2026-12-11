import { Component, input } from '@angular/core';
import { IconComponent } from '../icon/icon';

export type StatTone = '' | 'green' | 'amber' | 'rose';

// One number tile: icon + label + big value (+ an optional small note).
//   <app-stat-card icon="laptop" label="Total" [value]="assets().length" />
@Component({
  selector: 'app-stat-card',
  imports: [IconComponent],
  host: { class: 'stat' },
  templateUrl: './stat-card.html',
})
export class StatCardComponent {
  readonly icon = input.required<string>();
  readonly label = input.required<string>();
  readonly value = input<string | number | null>();
  readonly note = input<string>();
  readonly tone = input<StatTone>('');
}
