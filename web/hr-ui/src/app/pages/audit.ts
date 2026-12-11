import { Component, OnInit, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ApiService, errorMessage } from '../core/api.service';
import { AuditItem } from '../core/models';

// Everything that happened in the system, built from the integration events (the Audit service listens to all of them).
@Component({
  selector: 'app-audit',
  imports: [FormsModule, DatePipe],
  template: `
    <div class="page-head">
      <div><h2>Audit log</h2><p>Every business event from every service, newest first. Recorded by the Audit service from RabbitMQ.</p></div>
      <select [ngModel]="source()" (ngModelChange)="source.set($event); load(1)" aria-label="Service">
        <option value="">All services</option>
        @for (s of sources; track s) { <option [value]="s">{{ s }}</option> }
      </select>
    </div>
    @if (error()) { <p class="error">{{ error() }}</p> }

    <div class="card timeline">
      @for (i of items(); track i.id) {
        <div class="tl-row">
          <span class="tl-dot" [attr.data-source]="i.source"></span>
          <div class="tl-body">
            <div><b>{{ i.summary }}</b></div>
            <small class="muted">{{ i.occurredOnUtc | date: 'MMM d, y, HH:mm:ss' }} · {{ i.source }} · {{ i.eventType }}</small>
            <button class="ghost small" (click)="open.set(open() === i.id ? null : i.id)">{{ open() === i.id ? 'Hide' : 'Event data' }}</button>
            @if (open() === i.id) { <pre>{{ pretty(i.payloadJson) }}</pre> }
          </div>
        </div>
      } @empty { <p class="empty">Nothing recorded yet.</p> }
    </div>

    @if (total() > pageSize) {
      <div class="toolbar">
        <button class="secondary small" [disabled]="page() === 1" (click)="load(page() - 1)">← Newer</button>
        <span class="muted">Page {{ page() }} of {{ pages() }} · {{ total() }} events</span>
        <button class="secondary small" [disabled]="page() >= pages()" (click)="load(page() + 1)">Older →</button>
      </div>
    }
  `,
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
