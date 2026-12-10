import { DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { ApiService, errorMessage } from '../core/api.service';
import { AuthService } from '../core/auth.service';
import { AttendanceRecord, Leave } from '../core/models';

@Component({
  selector: 'app-dashboard',
  imports: [DatePipe],
  template: `
    <h2>Welcome, {{ auth.user()?.email }}</h2>
    <p class="muted">Roles: {{ auth.user()?.roles?.join(', ') }}</p>

    <div class="grid">
      @if (auth.user()?.employeeId; as employeeId) {
        <section class="card">
          <h3>My attendance today</h3>
          @if (today(); as record) {
            <p>Checked in at <b>{{ record.checkInUtc | date: 'shortTime' }}</b></p>
            @if (record.checkOutUtc) {
              <p>Checked out at <b>{{ record.checkOutUtc | date: 'shortTime' }}</b> ({{ record.hoursWorked }} h)</p>
            } @else {
              <button (click)="checkOut(employeeId)">Check out</button>
            }
          } @else {
            <p class="muted">Not checked in yet.</p>
            <button (click)="checkIn(employeeId)">Check in</button>
          }
        </section>

        <section class="card">
          <h3>My leaves</h3>
          <p><span class="big">{{ pending() }}</span> pending</p>
          <p><span class="big">{{ approvedDays() }}</span> approved days</p>
        </section>
      }

      @if (auth.isManagerOrAdmin()) {
        <section class="card">
          <h3>Company</h3>
          <p><span class="big">{{ employeeCount() }}</span> active employees</p>
          <p><span class="big">{{ presentToday() }}</span> checked in today</p>
        </section>
      }
    </div>
    @if (error()) { <p class="error">{{ error() }}</p> }
  `,
})
export class DashboardPage implements OnInit {
  protected readonly auth = inject(AuthService);
  private readonly api = inject(ApiService);

  readonly today = signal<AttendanceRecord | null>(null);
  readonly pending = signal(0);
  readonly approvedDays = signal(0);
  readonly employeeCount = signal(0);
  readonly presentToday = signal(0);
  readonly error = signal('');

  async ngOnInit() {
    const employeeId = this.auth.user()?.employeeId;
    try {
      if (employeeId) {
        await this.loadToday(employeeId);
        const leaves: Leave[] = await this.api.leaves(employeeId);
        this.pending.set(leaves.filter(l => l.status === 'Pending').length);
        this.approvedDays.set(leaves.filter(l => l.status === 'Approved').reduce((sum, l) => sum + l.days, 0));
      }
      if (this.auth.isManagerOrAdmin()) {
        this.employeeCount.set((await this.api.employees()).length);
        this.presentToday.set((await this.api.today()).length);
      }
    } catch (e) {
      this.error.set(errorMessage(e));
    }
  }

  async checkIn(employeeId: string) {
    await this.run(async () => this.today.set(await this.api.checkIn(employeeId)));
  }

  async checkOut(employeeId: string) {
    await this.run(async () => this.today.set(await this.api.checkOut(employeeId)));
  }

  private async loadToday(employeeId: string) {
    try {
      this.today.set(await this.api.myToday(employeeId));
    } catch (e) {
      if (e instanceof HttpErrorResponse && e.status === 404) this.today.set(null); // not checked in
      else throw e;
    }
  }

  private async run(action: () => Promise<void>) {
    this.error.set('');
    try { await action(); } catch (e) { this.error.set(errorMessage(e)); }
  }
}
