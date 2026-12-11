import { Component, computed, input, signal } from '@angular/core';

export interface Series { key: string; name: string; color: string; }
export interface Column { label: string; fullLabel: string; values: Record<string, number>; }

// Vertical columns. With 1 series = simple columns; with several = STACKED (each part one series).
// Hover / keyboard focus shows a tooltip; "Show as table" gives the same numbers as text.
@Component({
  selector: 'app-column-chart',
  template: `
    @if (series().length > 1) {
      <div class="legend-row">
        @for (s of series(); track s.key) { <span class="legend-item"><i [style.background]="s.color"></i>{{ s.name }}</span> }
        <button class="small secondary table-toggle" (click)="asTable.set(!asTable())">{{ asTable() ? 'Show as chart' : 'Show as table' }}</button>
      </div>
    }

    @if (asTable()) {
      <table class="compact">
        <thead><tr><th>{{ unitLabel() }}</th>@for (s of series(); track s.key) { <th>{{ s.name }}</th> }<th>Total</th></tr></thead>
        <tbody>
          @for (c of columns(); track c.label) {
            <tr><td>{{ c.fullLabel }}</td>@for (s of series(); track s.key) { <td>{{ c.values[s.key] }}</td> }<td><b>{{ total(c) }}</b></td></tr>
          }
        </tbody>
      </table>
    } @else {
      <div class="col-chart">
        <div class="col-grid">
          @for (t of ticks(); track t) { <div class="col-gridline" [style.bottom.%]="(t / scaleMax()) * 100"><span>{{ t }}</span></div> }
        </div>
        <div class="col-plot">
          @for (c of columns(); track c.label; let i = $index) {
            <div class="col-slot" tabindex="0" [attr.aria-label]="describe(c)"
                 (mouseenter)="hover.set(i)" (mouseleave)="hover.set(null)" (focus)="hover.set(i)" (blur)="hover.set(null)">
              @if (total(c) > 0 && showTotals()) { <span class="col-total" [style.bottom.%]="(total(c) / scaleMax()) * 100">{{ total(c) }}</span> }
              <div class="col-stack" [style.height.%]="(total(c) / scaleMax()) * 100">
                @for (s of stackOrder(); track s.key) {
                  @if (c.values[s.key] > 0) { <div class="col-seg" [style.background]="s.color" [style.flex-grow]="c.values[s.key]"></div> }
                }
              </div>
              @if (hover() === i) {
                <div class="col-tip" [class.left]="i > columns().length / 2">
                  <b>{{ c.fullLabel }}</b>
                  @for (s of series(); track s.key) {
                    <span>@if (series().length > 1) { <i [style.background]="s.color"></i> }{{ s.name }}: <b>{{ c.values[s.key] }}</b></span>
                  }
                  @if (series().length > 1) { <span class="muted">Total: {{ total(c) }}</span> }
                </div>
              }
            </div>
          }
        </div>
        <div class="col-axis">@for (c of columns(); track c.label) { <span>{{ c.label }}</span> }</div>
      </div>
    }
  `,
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
