import { CurrencyPipe, DecimalPipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ApiService, errorMessage } from '../../core/api.service';
import { EmployeeStats, LeaveStats } from '../../core/models';
import { BarItem, BarListComponent } from './bar-list';
import { Column, ColumnChartComponent, Series } from './column-chart';

const SHORT_MONTHS = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'];
const money = new Intl.NumberFormat('en-US', { style: 'currency', currency: 'USD', maximumFractionDigits: 0 });

// Categorical colors in a FIXED order (validated for color-blind readers). A leave type always keeps its color.
const LEAVE_SERIES: Series[] = [
  { key: 'annual', name: 'Annual', color: 'var(--series-1)' },
  { key: 'sick', name: 'Sick', color: 'var(--series-2)' },
  { key: 'unpaid', name: 'Unpaid', color: 'var(--series-3)' },
];
const HIRES_SERIES: Series[] = [{ key: 'hires', name: 'Hires', color: 'var(--series-1)' }];

@Component({
  selector: 'app-reports',
  imports: [FormsModule, CurrencyPipe, DecimalPipe, BarListComponent, ColumnChartComponent],
  template: `
    <div class="viz-root">
      <h2>Reports</h2>
      @if (error()) { <p class="error">{{ error() }}</p> }

      @if (employees(); as e) {
        <div class="kpis">
          <div class="kpi"><span class="kpi-label">Active employees</span><span class="kpi-value">{{ e.activeEmployees }}</span>
            <span class="kpi-note">{{ e.inactiveEmployees }} inactive</span></div>
          <div class="kpi"><span class="kpi-label">Departments</span><span class="kpi-value">{{ e.departments }}</span></div>
          <div class="kpi"><span class="kpi-label">Monthly payroll</span><span class="kpi-value">{{ e.monthlyPayroll | currency: 'USD' : 'symbol' : '1.0-0' }}</span>
            <span class="kpi-note">base salaries, before tax</span></div>
          <div class="kpi"><span class="kpi-label">Average tenure</span><span class="kpi-value">{{ e.averageTenureYears | number: '1.1-1' }}</span>
            <span class="kpi-note">years</span></div>
          @if (leave(); as l) {
            <div class="kpi"><span class="kpi-label">On leave today</span><span class="kpi-value">{{ l.onLeaveToday }}</span></div>
            <div class="kpi"><span class="kpi-label">Pending requests</span><span class="kpi-value">{{ l.pendingRequests }}</span></div>
          }
        </div>

        <div class="grid">
          <section class="card chart-card">
            <h3>Headcount by department</h3>
            <app-bar-list [items]="headcount()" />
          </section>
          <section class="card chart-card">
            <h3>Monthly payroll by department</h3>
            <app-bar-list [items]="payroll()" />
          </section>
        </div>
      }

      <section class="card chart-card">
        <div class="title-row">
          <h3>Approved leave days per month</h3>
          <select [ngModel]="year()" (ngModelChange)="changeYear($event)" name="year">
            @for (y of years; track y) { <option [ngValue]="y">{{ y }}</option> }
          </select>
        </div>
        <app-column-chart [series]="leaveSeries" [columns]="leaveColumns()" unitLabel="Month" />
      </section>

      <section class="card chart-card">
        <h3>New hires, last 12 months</h3>
        <app-column-chart [series]="hiresSeries" [columns]="hireColumns()" unitLabel="Month" />
      </section>
    </div>
  `,
})
export class ReportsPage implements OnInit {
  private readonly api = inject(ApiService);

  readonly leaveSeries = LEAVE_SERIES;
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
    values: { annual: m.annual, sick: m.sick, unpaid: m.unpaid },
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
