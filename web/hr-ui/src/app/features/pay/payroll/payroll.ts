import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ApiService, errorMessage } from '../../../core/api.service';
import { PayrollRunDetails, PayrollRunSummary, Payslip } from '../../../core/models';
import { AlertsComponent } from '../../../shared/alerts/alerts';
import { PageHeaderComponent } from '../../../shared/page-header/page-header';

const MONTHS = ['January', 'February', 'March', 'April', 'May', 'June', 'July', 'August', 'September', 'October', 'November', 'December'];

// Admin: run the payroll of a month, see past runs and their payslips.
@Component({
  selector: 'app-payroll',
  imports: [PageHeaderComponent, AlertsComponent, FormsModule, CurrencyPipe, DatePipe],
  templateUrl: './payroll.html',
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
