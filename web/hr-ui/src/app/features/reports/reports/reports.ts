import { CurrencyPipe, DecimalPipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ApiService, errorMessage } from '../../../core/api.service';
import { EmployeeStats, LeaveStats } from '../../../core/models';
import { BarItem, BarListComponent } from '../bar-list/bar-list';
import { Column, ColumnChartComponent, Series } from '../column-chart/column-chart';
import { seriesColor } from '../../../core/leave-types';
import { AlertsComponent } from '../../../shared/alerts/alerts';

const SHORT_MONTHS = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'];
const money = new Intl.NumberFormat('en-US', { style: 'currency', currency: 'USD', maximumFractionDigits: 0 });

const HIRES_SERIES: Series[] = [{ key: 'hires', name: 'Hires', color: 'var(--series-1)' }];

@Component({
  selector: 'app-reports',
  imports: [AlertsComponent, FormsModule, CurrencyPipe, DecimalPipe, BarListComponent, ColumnChartComponent],
  templateUrl: './reports.html',
})
export class ReportsPage implements OnInit {
  private readonly api = inject(ApiService);

  // One series per leave type from the database, colored by its fixed position (see core/leave-types.ts).
  readonly leaveSeries = computed<Series[]>(() => (this.leave()?.types ?? []).map((t, i) => ({ key: t, name: t, color: seriesColor(i) })));
  readonly hiresSeries = HIRES_SERIES;
  readonly years = [new Date().getFullYear() + 1, new Date().getFullYear(), new Date().getFullYear() - 1];

  readonly employees = signal<EmployeeStats | null>(null);
  readonly leave = signal<LeaveStats | null>(null);
  readonly year = signal(new Date().getFullYear());
  readonly error = signal('');

  readonly headcount = computed<BarItem[]>(() => (this.employees()?.byDepartment ?? [])
    .map(d => ({ label: d.department, value: d.headcount, display: `${d.headcount}` })));

  readonly payroll = computed<BarItem[]>(() => [...(this.employees()?.byDepartment ?? [])]
    .sort((a, b) => b.monthlyPayroll - a.monthlyPayroll)
    .map(d => ({ label: d.department, value: d.monthlyPayroll, display: money.format(d.monthlyPayroll) })));

  readonly leaveColumns = computed<Column[]>(() => (this.leave()?.byMonth ?? []).map(m => ({
    label: SHORT_MONTHS[m.month - 1], fullLabel: `${SHORT_MONTHS[m.month - 1]} ${this.year()}`,
    values: m.days,
  })));

  readonly hireColumns = computed<Column[]>(() => (this.employees()?.hiresLast12Months ?? []).map(h => ({
    label: SHORT_MONTHS[h.month - 1], fullLabel: `${SHORT_MONTHS[h.month - 1]} ${h.year}`, values: { hires: h.hires },
  })));

  async ngOnInit() {
    try {
      this.employees.set(await this.api.employeeStats());
      await this.loadLeave();
    } catch (e) { this.error.set(errorMessage(e)); }
  }

  async changeYear(year: number) {
    this.year.set(year);
    await this.loadLeave();
  }

  private async loadLeave() {
    try { this.leave.set(await this.api.leaveStats(this.year())); } catch (e) { this.error.set(errorMessage(e)); }
  }
}
