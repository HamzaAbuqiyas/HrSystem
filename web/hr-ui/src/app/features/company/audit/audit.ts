import { Component, OnInit, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ApiService, errorMessage } from '../../../core/api.service';
import { AuditItem } from '../../../core/models';
import { AlertsComponent } from '../../../shared/alerts/alerts';
import { PageHeaderComponent } from '../../../shared/page-header/page-header';

// Everything that happened in the system, built from the integration events (the Audit service listens to all of them).
@Component({
  selector: 'app-audit',
  imports: [PageHeaderComponent, AlertsComponent, FormsModule, DatePipe],
  templateUrl: './audit.html',
})
export class AuditPage implements OnInit {
  private readonly api = inject(ApiService);
  readonly sources = ['Employees', 'Leave', 'Payroll', 'Expenses', 'Recruitment', 'Onboarding', 'Development', 'Engagement'];
  readonly pageSize = 50;
  readonly items = signal<AuditItem[]>([]);
  readonly total = signal(0);
  readonly page = signal(1);
  readonly source = signal('');
  readonly open = signal<string | null>(null);
  readonly error = signal('');

  ngOnInit() { return this.load(1); }
  pages() { return Math.ceil(this.total() / this.pageSize); }
  pretty(json: string) { try { return JSON.stringify(JSON.parse(json), null, 2); } catch { return json; } }

  async load(page: number) {
    try {
      const r = await this.api.audit(page, this.source());
      this.items.set(r.items); this.total.set(r.total); this.page.set(r.page);
    } catch (e) { this.error.set(errorMessage(e)); }
  }
}
