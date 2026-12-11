import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ApiService, errorMessage } from '../../../core/api.service';
import { AuthService } from '../../../core/auth.service';
import { Employee, Leave, LeaveBalance, LeaveType, LeaveTypeInfo } from "../../../core/models";
import { AlertsComponent } from '../../../shared/alerts/alerts';
import { PageHeaderComponent } from '../../../shared/page-header/page-header';

@Component({
  selector: 'app-leaves',
  imports: [PageHeaderComponent, AlertsComponent, FormsModule],
  templateUrl: './my-leaves.html',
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
        this.employees.set(await this.api.peopleIManage(this.auth.isAdmin(), this.auth.user()?.employeeId)); // managers: their team only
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
