import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ApiService, errorMessage } from '../core/api.service';
import { PayrollRunDetails, PayrollRunSummary, Payslip } from '../core/models';

const MONTHS = ['January', 'February', 'March', 'April', 'May', 'June', 'July', 'August', 'September', 'October', 'November', 'December'];

// Admin: run the payroll of a month, see past runs and their payslips.
@Component({
  selector: 'app-payroll',
  imports: [FormsModule, CurrencyPipe, DatePipe],
  template: `
    <h2>Payroll</h2>

    <form class="card narrow" (ngSubmit)="run()">
      <h3>Run payroll</h3>
      <p class="muted small-note">Salaries come from Employees, unpaid leave days from Leave. Each employee gets a payslip and an email.</p>
      <div class="row">
        <label>Month
          <select name="month" [(ngModel)]="month">
            @for (m of months; track $index) { <option [ngValue]="$index + 1">{{ m }}</option> }
          </select>
        </label>
        <label>Year <input name="year" type="number" [(ngModel)]="year" /></label>
      </div>
      <button type="submit" [disabled]="busy()">{{ busy() ? 'Running…' : 'Run payroll' }}</button>
    </form>

    @if (message()) { <p class="success">{{ message() }}</p> }
    @if (error()) { <p class="error">{{ error() }}</p> }

    <h3>Past runs</h3>
    <table>
      <thead><tr><th>Month</th><th>Employees</th><th>Working days</th><th>Total gross</th><th>Total net</th><th>Run by</th><th></th></tr></thead>
      <tbody>
        @for (r of runs(); track r.id) {
          <tr [class.selected]="selected()?.summary?.id === r.id">
            <td><b>{{ months[r.month - 1] }} {{ r.year }}</b></td>
            <td>{{ r.employees }}</td>
            <td>{{ r.workingDays }}</td>
            <td>{{ r.totalGross | currency: 'USD' }}</td>
            <td>{{ r.totalNet | currency: 'USD' }}</td>
            <td class="muted">{{ r.createdBy }} · {{ r.createdAtUtc | date: 'short' }}</td>
            <td><button class="small" (click)="open(r)">Payslips</button></td>
          </tr>
        } @empty { <tr><td colspan="7" class="muted">No payroll run yet.</td></tr> }
      </tbody>
    </table>

    @if (selected(); as s) {
      <h3>Payslips — {{ months[s.summary.month - 1] }} {{ s.summary.year }}</h3>
      <table>
        <thead><tr><th>Employee</th><th>Base</th><th>Unpaid days</th><th>Gross</th><th>Social sec.</th><th>Tax</th><th>Net</th><th></th></tr></thead>
        <tbody>
          @for (p of s.payslips; track p.id) {
            <tr>
              <td>{{ p.employeeName }}<br /><small class="muted">{{ p.jobTitle }} · {{ p.departmentName }}</small></td>
              <td>{{ p.baseSalary | currency: 'USD' }}</td>
              <td>{{ p.unpaidDays }}</td>
              <td>{{ p.grossPay | currency: 'USD' }}</td>
              <td>{{ p.socialSecurity | currency: 'USD' }}</td>
              <td>{{ p.incomeTax | currency: 'USD' }}</td>
              <td><b>{{ p.netPay | currency: 'USD' }}</b></td>
              <td><button class="small secondary" (click)="download(p)">PDF</button></td>
            </tr>
          }
        </tbody>
      </table>
    }
  `,
})
export class PayrollPage implements OnInit {
  private readonly api = inject(ApiService);
  readonly months = MONTHS;

  readonly runs = signal<PayrollRunSummary[]>([]);
  readonly selected = signal<PayrollRunDetails | null>(null);
  readonly busy = signal(false);
  readonly error = signal('');
  readonly message = signal('');

  // Default: last month (this month isn't finished yet).
  month = new Date(new Date().getFullYear(), new Date().getMonth() - 1, 1).getMonth() + 1;
  year = new Date(new Date().getFullYear(), new Date().getMonth() - 1, 1).getFullYear();

  async ngOnInit() { await this.load(); }

  async run() {
    this.error.set(''); this.message.set(''); this.busy.set(true);
    try {
      const run = await this.api.runPayroll(this.year, this.month);
      this.message.set(`Payroll of ${MONTHS[run.month - 1]} ${run.year} done: ${run.employees} payslips.`);
      await this.load();
      await this.open(run);
    } catch (e) {
      this.error.set(errorMessage(e));
    } finally {
      this.busy.set(false);
    }
  }

  async open(run: PayrollRunSummary) {
    try { this.selected.set(await this.api.payrollRun(run.id)); } catch (e) { this.error.set(errorMessage(e)); }
  }

  async download(p: Payslip) {
    try { await this.api.downloadPayslip(p); } catch (e) { this.error.set(errorMessage(e)); }
  }

  private async load() {
    try { this.runs.set(await this.api.payrollRuns()); } catch (e) { this.error.set(errorMessage(e)); }
  }
}
