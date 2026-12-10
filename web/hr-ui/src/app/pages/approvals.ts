import { Component, OnInit, inject, signal } from '@angular/core';
import { ApiService, errorMessage } from '../core/api.service';
import { AuthService } from '../core/auth.service';
import { Leave } from '../core/models';

interface PendingLeave extends Leave { employeeName: string; }

@Component({
  selector: 'app-approvals',
  template: `
    <h2>Approvals</h2>
    <p class="muted">{{ auth.isAdmin() ? 'Pending leaves of all employees.' : 'Pending leaves of your team.' }}</p>

    @if (message()) { <p class="success">{{ message() }}</p> }
    @if (error()) { <p class="error">{{ error() }}</p> }

    <table>
      <thead><tr><th>Employee</th><th>Type</th><th>From</th><th>To</th><th>Days</th><th>Reason</th><th></th></tr></thead>
      <tbody>
        @for (l of pending(); track l.id) {
          <tr>
            <td>{{ l.employeeName }}</td><td>{{ l.type }}</td><td>{{ l.startDate }}</td><td>{{ l.endDate }}</td>
            <td>{{ l.days }}</td><td>{{ l.reason }}</td>
            <td class="actions">
              <button class="small" (click)="decide(l, true)">Approve</button>
              <button class="small danger" (click)="decide(l, false)">Reject</button>
            </td>
          </tr>
        } @empty {
          <tr><td colspan="7" class="muted">Nothing to approve 🎉</td></tr>
        }
      </tbody>
    </table>
  `,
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

  // Leave only knows EmployeeIds. So: get the team from Employees, then each person's leaves from Leave.
  private async load() {
    try {
      const me = this.auth.user()?.employeeId;
      const team = (await this.api.employees())
        .filter(e => this.auth.isAdmin() ? e.id !== me : e.managerId === me);

      const perEmployee = await Promise.all(team.map(async e =>
        (await this.api.leaves(e.id))
          .filter(l => l.status === 'Pending')
          .map(l => ({ ...l, employeeName: `${e.firstName} ${e.lastName}` }))));

      this.pending.set(perEmployee.flat().sort((a, b) => a.startDate.localeCompare(b.startDate)));
    } catch (e) {
      this.error.set(errorMessage(e));
    }
  }
}
