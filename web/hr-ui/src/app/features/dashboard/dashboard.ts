import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { RouterLink } from '@angular/router';
import { ApiService, errorMessage } from '../../core/api.service';
import { AuthService } from '../../core/auth.service';
import { Announcement, AttendanceRecord, Employee, Leave, LeaveBalance, Survey } from '../../core/models';
import { IconComponent } from '../../shared/icon/icon';
import { AlertsComponent } from '../../shared/alerts/alerts';
import { StatCardComponent } from '../../shared/stat-card/stat-card';

@Component({
  selector: 'app-dashboard',
  imports: [AlertsComponent, StatCardComponent, DatePipe, RouterLink, IconComponent],
  templateUrl: './dashboard.html',
})
export class DashboardPage implements OnInit {
  protected readonly auth = inject(AuthService);
  private readonly api = inject(ApiService);
  readonly now = new Date();

  readonly today = signal<AttendanceRecord | null>(null);
  readonly pending = signal(0);
  readonly balances = signal<LeaveBalance[]>([]);
  readonly employeeCount = signal(0);
  readonly presentToday = signal(0);
  readonly firstName = signal('');
  readonly error = signal('');
  readonly news = signal<Announcement[]>([]);
  readonly survey = signal<Survey | null>(null);
  readonly people = signal<Employee[]>([]);

  // Birthdays and work anniversaries this month, from the Employees list (no extra service needed).
  readonly celebrations = computed(() => {
    const month = this.now.getMonth(), year = this.now.getFullYear();
    const fmt = (d: Date) => d.toLocaleDateString('en-US', { month: 'short', day: 'numeric' });
    const list: { key: string; name: string; initials: string; what: string; day: string; sort: number; emoji: string }[] = [];
    for (const e of this.people()) {
      const name = e.firstName + ' ' + e.lastName, initials = (e.firstName[0] + e.lastName[0]).toUpperCase();
      if (e.dateOfBirth) {
        const b = new Date(e.dateOfBirth + 'T00:00:00');
        if (b.getMonth() === month) list.push({ key: e.id + 'b', name, initials, what: 'Birthday', day: fmt(b), sort: b.getDate(), emoji: '🎂' });
      }
      const h = new Date(e.hireDate + 'T00:00:00'), years = year - h.getFullYear();
      if (h.getMonth() === month && years >= 1) list.push({ key: e.id + 'h', name, initials, what: years + ' year' + (years > 1 ? 's' : '') + ' with us', day: fmt(h), sort: h.getDate(), emoji: '🎉' });
    }
    return list.sort((a, b) => a.sort - b.sort);
  });

  // The first leave type in the admin's list is the main one (normally the annual allowance).
  readonly mainBalance = computed(() => this.balances()[0] ?? null);
  readonly greeting = computed(() => {
    const hour = this.now.getHours();
    return hour < 12 ? 'Good morning' : hour < 18 ? 'Good afternoon' : 'Good evening';
  });

  async ngOnInit() {
    const employeeId = this.auth.user()?.employeeId;
    try {
      // The calls don't depend on each other: start them ALL, then wait (parallel, not one after another).
      const tasks: Promise<unknown>[] = [];
      if (employeeId) {
        tasks.push(
          this.loadToday(employeeId),
          this.api.leaves(employeeId).then((leaves: Leave[]) => this.pending.set(leaves.filter(l => l.status === "Pending").length)),
          this.api.leaveBalance(employeeId, this.now.getFullYear()).then(b => this.balances.set(b)),
          this.api.employee(employeeId).then(e => this.firstName.set(e.firstName)));
      }
      if (this.auth.isManagerOrAdmin()) {
        tasks.push(
          this.api.employees().then(list => this.employeeCount.set(list.length)),
          this.api.today().then(list => this.presentToday.set(list.length)));
      }
      tasks.push(
        this.api.announcements(3).then(n => this.news.set(n)),
        this.api.surveys().then(list => this.survey.set(employeeId ? list.find(x => x.isOpen && !x.answered) ?? null : null)),
        this.api.employees().then(list => this.people.set(list)));
      await Promise.all(tasks);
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
