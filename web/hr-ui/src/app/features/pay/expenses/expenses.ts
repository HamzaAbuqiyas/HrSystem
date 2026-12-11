import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { CurrencyPipe, DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ApiService, errorMessage } from '../../../core/api.service';
import { AuthService } from '../../../core/auth.service';
import { ExpenseCategory, ExpenseClaim, ExpenseStatus, LookupItem } from '../../../core/models';
import { AlertsComponent } from '../../../shared/alerts/alerts';
import { StatCardComponent } from '../../../shared/stat-card/stat-card';
import { PageHeaderComponent } from '../../../shared/page-header/page-header';

@Component({
  selector: 'app-expenses',
  imports: [PageHeaderComponent, StatCardComponent, AlertsComponent, FormsModule, CurrencyPipe, DatePipe],
  templateUrl: './expenses.html',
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
