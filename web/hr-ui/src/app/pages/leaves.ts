import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ApiService, errorMessage } from '../core/api.service';
import { AuthService } from '../core/auth.service';
import { Employee, Leave, LeaveBalance, LeaveType, LeaveTypeInfo } from "../core/models";

@Component({
  selector: 'app-leaves',
  imports: [FormsModule],
  template: `
    <h2>Leave</h2>

    @if (!employeeId && !auth.isManagerOrAdmin()) {
      <p class="muted">Your login is not linked to an employee record.</p>
    } @else {
      <div class="balances">
        @for (b of balances(); track b.leaveType) {
          <div class="card balance">
            <span class="muted">{{ b.leaveType }} {{ year }}</span>
            <span class="big">{{ b.remaining }}</span>
            <span class="muted">of {{ b.entitled }} days left</span>
            <div class="bar"><div class="used" [style.width.%]="pct(b.used, b.entitled)"></div><div class="pending" [style.width.%]="pct(b.pending, b.entitled)"></div></div>
            <small class="muted">{{ b.used }} taken · {{ b.pending }} pending</small>
          </div>
        }
      </div>
      <p class="muted small-note">Only working days count: weekends and public holidays are free.</p>

      <form class="card narrow" (ngSubmit)="request()">
        <h3>Request a leave</h3>
        @if (auth.isManagerOrAdmin()) {
          <label>For
            <select name="employee" [(ngModel)]="employeeId" (ngModelChange)="loadHistory()">
              @for (e of employees(); track e.id) { <option [value]="e.id">{{ e.firstName }} {{ e.lastName }}</option> }
            </select>
          </label>
        }
        <label>Type
          <select name="type" [(ngModel)]="form.type">
            @for (t of types(); track t.name) { <option [value]="t.name">{{ t.name }}{{ t.isPaid ? '' : ' (unpaid)' }}</option> }
          </select>
        </label>
        <div class="row">
          <label>From <input name="start" type="date" [(ngModel)]="form.startDate" required /></label>
          <label>To <input name="end" type="date" [(ngModel)]="form.endDate" required /></label>
        </div>
        <label>Reason <input name="reason" [(ngModel)]="form.reason" required maxlength="500" /></label>
        <button type="submit">Send request</button>
      </form>

      @if (message()) { <p class="success">{{ message() }}</p> }
      @if (error()) { <p class="error">{{ error() }}</p> }

      <h3>History</h3>
      <table>
        <thead><tr><th>Type</th><th>From</th><th>To</th><th>Days</th><th>Reason</th><th>Status</th><th></th></tr></thead>
        <tbody>
          @for (l of leaves(); track l.id) {
            <tr>
              <td>{{ l.type }}</td><td>{{ l.startDate }}</td><td>{{ l.endDate }}</td><td>{{ l.days }}</td>
              <td>{{ l.reason }}</td>
              <td><span class="badge" [class]="l.status.toLowerCase()">{{ l.status }}</span></td>
              <td>@if (l.status === 'Pending') { <button class="small" (click)="cancel(l)">Cancel</button> }</td>
            </tr>
          } @empty {
            <tr><td colspan="7" class="muted">No leaves yet.</td></tr>
          }
        </tbody>
      </table>
    }
  `,
})
export class LeavesPage implements OnInit {
  protected readonly auth = inject(AuthService);
  private readonly api = inject(ApiService);

  readonly employees = signal<Employee[]>([]);
  readonly types = signal<LeaveTypeInfo[]>([]); // from the database (admin Settings), not hard-coded
  readonly leaves = signal<Leave[]>([]);
  readonly balances = signal<LeaveBalance[]>([]);
  readonly year = new Date().getFullYear();
  readonly error = signal('');
  readonly message = signal('');

  employeeId = this.auth.user()?.employeeId ?? '';
  form = { type: '' as LeaveType, startDate: '', endDate: '', reason: '' };

  async ngOnInit() {
    try {
      this.types.set(await this.api.leaveTypes());
      this.form.type = this.types()[0]?.name ?? '';
      if (this.auth.isManagerOrAdmin()) {
        this.employees.set(await this.api.employees());
        if (!this.employeeId && this.employees().length) this.employeeId = this.employees()[0].id;
      }
      await this.loadHistory();
    } catch (e) {
      this.error.set(errorMessage(e));
    }
  }

  async loadHistory() {
    if (!this.employeeId) return;
    this.leaves.set(await this.api.leaves(this.employeeId));
    this.balances.set(await this.api.leaveBalance(this.employeeId, this.year));
  }

  pct(part: number, total: number) { return total ? Math.min(100, (part / total) * 100) : 0; }

  async request() {
    await this.run(async () => {
      await this.api.requestLeave({ employeeId: this.employeeId, ...this.form });
      this.message.set('Leave requested. Your manager has been notified.');
      this.form = { type: this.types()[0]?.name ?? '', startDate: '', endDate: '', reason: '' };
    });
  }

  async cancel(leave: Leave) {
    await this.run(async () => {
      await this.api.cancelLeave(leave.id);
      this.message.set('Leave cancelled.');
    });
  }

  private async run(action: () => Promise<void>) {
    this.error.set('');
    this.message.set('');
    try {
      await action();
      await this.loadHistory();
    } catch (e) {
      this.error.set(errorMessage(e));
    }
  }
}
