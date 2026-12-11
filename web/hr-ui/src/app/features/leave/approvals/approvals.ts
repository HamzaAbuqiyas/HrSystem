import { Component, OnInit, inject, signal } from '@angular/core';
import { ApiService, errorMessage } from '../../../core/api.service';
import { AuthService } from '../../../core/auth.service';
import { Leave } from '../../../core/models';
import { AlertsComponent } from '../../../shared/alerts/alerts';
import { PageHeaderComponent } from '../../../shared/page-header/page-header';

interface PendingLeave extends Leave { employeeName: string; }

@Component({
  selector: 'app-approvals',
  imports: [PageHeaderComponent, AlertsComponent],
  templateUrl: './approvals.html',
})
export class ApprovalsPage implements OnInit {
  protected readonly auth = inject(AuthService);
  private readonly api = inject(ApiService);

  readonly pending = signal<PendingLeave[]>([]);
  readonly error = signal('');
  readonly message = signal('');

  async ngOnInit() { await this.load(); }

  async decide(leave: PendingLeave, approve: boolean) {
    this.error.set('');
    try {
      if (approve) await this.api.approveLeave(leave.id);
      else await this.api.rejectLeave(leave.id);
      this.message.set(`${leave.employeeName}'s leave was ${approve ? 'approved' : 'rejected'}. They will get an email.`);
      await this.load();
    } catch (e) {
      this.error.set(errorMessage(e));
    }
  }

  // TWO calls, whatever the company size: what I may decide (Leave filters by team), then the names of just those people.
  // (Before: every employee, then one Leave call PER employee: 5,000 calls for an admin.)
  private async load() {
    try {
      const leaves = await this.api.pendingLeaves();
      const names = new Map((await this.api.lookupEmployees(leaves.map(l => l.employeeId))).map(p => [p.id, p]));
      this.pending.set(leaves.map(l => {
        const p = names.get(l.employeeId);
        return { ...l, employeeName: p ? `${p.firstName} ${p.lastName}` : 'Former employee' };
      }));
    } catch (e) {
      this.error.set(errorMessage(e));
    }
  }
}
