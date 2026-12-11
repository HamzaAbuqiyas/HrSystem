import { Component, computed, input } from '@angular/core';

export interface BarItem { label: string; value: number; display: string; }

// Horizontal bars, ONE series (one color, no legend). The value is written at the end of each bar.
@Component({
  selector: 'app-bar-list',
  template: `
    <div class="bar-list" role="list">
      @for (item of items(); track item.label) {
        <div class="bar-row" role="listitem" tabindex="0" [attr.aria-label]="item.label + ': ' + item.display" [title]="item.label + ': ' + item.display">
          <span class="bar-label">{{ item.label }}</span>
          <div class="bar-track">
            <div class="bar-fill" [style.width.%]="pct(item.value)"></div>
            <span class="bar-value">{{ item.display }}</span>
          </div>
        </div>
      } @empty { <p class="muted">No data.</p> }
    </div>
  `,
})
export class BarListComponent {
  readonly items = input<BarItem[]>([]);
  private readonly max = computed(() => Math.max(0, ...this.items().map(i => i.value)));
  pct(value: number) { return this.max() ? (value / this.max()) * 85 : 0; } // 85%: leave room for the label
}
