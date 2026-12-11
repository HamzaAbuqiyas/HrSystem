import { CurrencyPipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { ApiService, errorMessage } from '../core/api.service';
import { Payslip } from '../core/models';

// Every employee: "my payslips" + PDF download.
@Component({
  selector: 'app-payslips',
  imports: [CurrencyPipe],
  template: `
    <h2>My payslips</h2>
    @if (error()) { <p class="error">{{ error() }}</p> }
    <div class="payslips">
      @for (p of payslips(); track p.id) {
        <div class="card payslip">
          <span class="muted">{{ monthName(p) }}</span>
          <span class="big">{{ p.netPay | currency: 'USD' }}</span>
          <small class="muted">net · gross {{ p.grossPay | currency: 'USD' }}
            @if (p.unpaidDays) { · {{ p.unpaidDays }} unpaid day(s) }</small>
          <button class="small secondary" (click)="download(p)">⬇ Download PDF</button>
        </div>
      } @empty {
        <p class="muted">No payslips yet. They appear here after HR runs the monthly payroll.</p>
      }
    </div>
  `,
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
