import { Component, computed, input, signal } from '@angular/core';

export interface Series { key: string; name: string; color: string; }
export interface Column { label: string; fullLabel: string; values: Record<string, number>; }

// Vertical columns. With 1 series = simple columns; with several = STACKED (each part one series).
// Hover / keyboard focus shows a tooltip; "Show as table" gives the same numbers as text.
@Component({
  selector: 'app-column-chart',
  templateUrl: './column-chart.html',
})
export class ColumnChartComponent {
  readonly series = input.required<Series[]>();
  readonly columns = input.required<Column[]>();
  readonly unitLabel = input('');
  readonly showTotals = input(true);

  readonly hover = signal<number | null>(null);
  readonly asTable = signal(false);

  // Series 1 sits on the baseline: in a flex column-reverse, the first child is the bottom.
  readonly stackOrder = computed(() => [...this.series()].reverse());

  // A "nice" top of the scale (1, 2, 5 x 10^n) and 4 recessive gridlines.
  readonly scaleMax = computed(() => {
    const max = Math.max(1, ...this.columns().map(c => this.total(c)));
    const step = niceStep(max / 4);
    return Math.ceil(max / step) * step;
  });
  readonly ticks = computed(() => {
    const step = niceStep(this.scaleMax() / 4);
    const result: number[] = [];
    for (let t = 0; t <= this.scaleMax(); t += step) result.push(t);
    return result;
  });

  total(c: Column) { return this.series().reduce((sum, s) => sum + (c.values[s.key] ?? 0), 0); }

  describe(c: Column) {
    return `${c.fullLabel}: ` + this.series().map(s => `${s.name} ${c.values[s.key]}`).join(', ');
  }
}

function niceStep(raw: number) {
  const power = Math.pow(10, Math.floor(Math.log10(Math.max(raw, 1))));
  const n = raw / power;
  return (n <= 1 ? 1 : n <= 2 ? 2 : n <= 5 ? 5 : 10) * power;
}
