import { CurrencyPipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { ApiService, errorMessage } from '../../../core/api.service';
import { Payslip } from '../../../core/models';
import { AlertsComponent } from '../../../shared/alerts/alerts';
import { PageHeaderComponent } from '../../../shared/page-header/page-header';

// Every employee: "my payslips" + PDF download.
@Component({
  selector: 'app-payslips',
  imports: [PageHeaderComponent, AlertsComponent, CurrencyPipe],
  templateUrl: './payslips.html',
})
export class PayslipsPage implements OnInit {
  private readonly api = inject(ApiService);
  readonly payslips = signal<Payslip[]>([]);
  readonly error = signal('');

  async ngOnInit() {
    try { this.payslips.set(await this.api.myPayslips()); } catch (e) { this.error.set(errorMessage(e)); }
  }

  monthName(p: Payslip) {
    return new Date(p.year, p.month - 1, 1).toLocaleDateString('en', { month: 'long', year: 'numeric' });
  }

  async download(p: Payslip) {
    try { await this.api.downloadPayslip(p); } catch (e) { this.error.set(errorMessage(e)); }
  }
}
