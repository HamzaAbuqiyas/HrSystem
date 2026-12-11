import { Component, computed, input } from '@angular/core';

export interface BarItem { label: string; value: number; display: string; }

// Horizontal bars, ONE series (one color, no legend). The value is written at the end of each bar.
@Component({
  selector: 'app-bar-list',
  templateUrl: './bar-list.html',
})
export class BarListComponent {
  readonly items = input<BarItem[]>([]);
  private readonly max = computed(() => Math.max(0, ...this.items().map(i => i.value)));
  pct(value: number) { return this.max() ? (value / this.max()) * 85 : 0; } // 85%: leave room for the label
}
