import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { CurrencyPipe, DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ApiService, errorMessage } from '../core/api.service';
import { AuthService } from '../core/auth.service';
import { ExpenseCategory, ExpenseClaim, ExpenseStatus, LookupItem } from '../core/models';
import { IconComponent } from '../ui/icon';

@Component({
  selector: 'app-expenses',
  imports: [FormsModule, CurrencyPipe, DatePipe, IconComponent],
  template: `
    <div class="page-head">
      <div><h2>Expenses</h2><p>Spent your own money for work? Claim it back: approved claims are paid with your next salary.</p></div>
      @if (auth.isManagerOrAdmin()) {
        <div class="seg">
          <button [class.on]="tab() === 'mine'" (click)="tab.set('mine')">My claims</button>
          <button [class.on]="tab() === 'team'" (click)="tab.set('team')">To approve @if (toApprove().length) { <span class="count">{{ toApprove().length }}</span> }</button>
        </div>
      }
    </div>

    @if (message()) { <p class="success">{{ message() }}</p> }
    @if (error()) { <p class="error">{{ error() }}</p> }

    @if (tab() === 'mine') {
      <div class="stats">
        <div class="stat"><span class="stat-icon amber"><app-icon name="clock" /></span><div><span class="stat-label">Waiting for approval</span><b class="stat-value">{{ sum('Submitted') | currency }}</b></div></div>
        <div class="stat"><span class="stat-icon"><app-icon name="check" /></span><div><span class="stat-label">Approved, paid next payroll</span><b class="stat-value">{{ sum('Approved') | currency }}</b></div></div>
        <div class="stat"><span class="stat-icon green"><app-icon name="wallet" /></span><div><span class="stat-label">Paid back</span><b class="stat-value">{{ sum('Paid') | currency }}</b></div></div>
      </div>

      @if (auth.user()?.employeeId) {
        <form class="card" (ngSubmit)="submit()">
          <h3>New claim</h3>
          <div class="row">
            <label>Category
              <select name="cat" [(ngModel)]="form.category">
                @for (c of categories(); track c.id) { <option [value]="c.name">{{ c.name }}</option> }
              </select>
            </label>
            <label>Amount ($) <input name="amount" type="number" min="0.01" max="10000" step="0.01" [(ngModel)]="form.amount" required /></label>
            <label>Date <input name="date" type="date" [(ngModel)]="form.expenseDate" [max]="today" required /></label>
          </div>
          <label>What was it for? <input name="desc" [(ngModel)]="form.description" required maxlength="500" placeholder="Taxi to the client meeting" /></label>
          <div class="row-end"><button type="submit">Submit claim</button></div>
        </form>
      }

      <table>
        <thead><tr><th>Date</th><th>Category</th><th>Description</th><th class="num">Amount</th><th>Status</th></tr></thead>
        <tbody>
          @for (c of mine(); track c.id) {
            <tr>
              <td>{{ c.expenseDate }}</td><td>{{ c.category }}</td>
              <td>{{ c.description }} @if (c.rejectionReason) { <br /><small class="muted">Reason: {{ c.rejectionReason }}</small> }</td>
              <td class="num">{{ c.amount | currency }}</td>
              <td><span class="badge" [class]="badge(c.status)">{{ c.status }}</span></td>
            </tr>
          } @empty { <tr><td colspan="5" class="empty">No claims yet.</td></tr> }
        </tbody>
      </table>
    } @else {
      <table>
        <thead><tr><th>Employee</th><th>Date</th><th>Category</th><th>Description</th><th class="num">Amount</th><th>Status</th><th></th></tr></thead>
        <tbody>
          @for (c of team(); track c.id) {
            <tr>
              <td>{{ c.employeeEmail }}</td><td>{{ c.expenseDate }}</td><td>{{ c.category }}</td><td>{{ c.description }}</td>
              <td class="num">{{ c.amount | currency }}</td>
              <td><span class="badge" [class]="badge(c.status)">{{ c.status }}</span>
                @if (c.decidedBy) { <br /><small class="muted">{{ c.decidedBy }}, {{ c.decidedAtUtc | date: 'MMM d' }}</small> }</td>
              <td class="actions">
                @if (c.status === 'Submitted' && c.employeeId !== auth.user()?.employeeId) {
                  <button class="small" (click)="decide(c, true)">Approve</button>
                  <button class="small danger" (click)="decide(c, false)">Reject</button>
                }
              </td>
            </tr>
          } @empty { <tr><td colspan="7" class="empty">No claims.</td></tr> }
        </tbody>
      </table>
    }
  `,
})
export class ExpensesPage implements OnInit {
  protected readonly auth = inject(AuthService);
  private readonly api = inject(ApiService);
  readonly categories = signal<LookupItem[]>([]); // admin-managed list (Settings)
  readonly today = new Date().toISOString().slice(0, 10);

  readonly tab = signal<'mine' | 'team'>(this.auth.user()?.employeeId ? 'mine' : 'team'); // an admin without an employee record has no claims of their own
  readonly mine = signal<ExpenseClaim[]>([]);
  readonly team = signal<ExpenseClaim[]>([]);
  readonly toApprove = computed(() => this.team().filter(c => c.status === 'Submitted' && c.employeeId !== this.auth.user()?.employeeId));
  readonly message = signal('');
  readonly error = signal('');
  form = { category: '' as ExpenseCategory, amount: null as number | null, expenseDate: this.today, description: '' };

  async ngOnInit() {
    this.categories.set(await this.api.lookups('expenses', 'ExpenseCategory'));
    this.form.category = this.categories()[0]?.name ?? '';
    await this.load();
  }

  sum(status: ExpenseStatus) { return this.mine().filter(c => c.status === status).reduce((a, c) => a + c.amount, 0); }
  badge(s: ExpenseStatus) { return 'badge ' + ({ Submitted: 'pending', Approved: 'info', Rejected: 'rejected', Paid: 'approved' })[s]; }

  async submit() {
    this.error.set(''); this.message.set('');
    try {
      await this.api.submitExpense({ ...this.form, amount: Number(this.form.amount) });
      this.message.set('Claim submitted. Your manager will review it.');
      this.form.amount = null; this.form.description = '';
      await this.load();
    } catch (e) { this.error.set(errorMessage(e)); }
  }

  async decide(c: ExpenseClaim, approve: boolean) {
    this.error.set(''); this.message.set('');
    const reason = approve ? null : prompt('Reason for rejecting (optional):');
    try {
      if (approve) await this.api.approveExpense(c.id); else await this.api.rejectExpense(c.id, reason || null);
      this.message.set(`Claim ${approve ? 'approved' : 'rejected'}. ${c.employeeEmail} gets an email.`);
      await this.load();
    } catch (e) { this.error.set(errorMessage(e)); }
  }

  private async load() {
    try {
      const [mine, team] = await Promise.all([this.api.myExpenses(), this.auth.isManagerOrAdmin() ? this.api.allExpenses() : Promise.resolve([])]);
      this.mine.set(mine); this.team.set(team);
    } catch (e) { this.error.set(errorMessage(e)); }
  }
}
