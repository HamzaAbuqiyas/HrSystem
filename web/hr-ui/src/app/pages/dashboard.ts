import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { RouterLink } from '@angular/router';
import { ApiService, errorMessage } from '../core/api.service';
import { AuthService } from '../core/auth.service';
import { Announcement, AttendanceRecord, Employee, Leave, LeaveBalance, Survey } from '../core/models';
import { IconComponent } from '../ui/icon';

@Component({
  selector: 'app-dashboard',
  imports: [DatePipe, RouterLink, IconComponent],
  template: `
    <section class="hero">
      <div>
        <h2>{{ greeting() }}{{ firstName() ? ', ' + firstName() : '' }} 👋</h2>
        <p>{{ now | date: 'EEEE, MMMM d' }} · {{ auth.user()?.roles?.join(' · ') }}</p>
      </div>
      @if (auth.user()?.employeeId; as employeeId) {
        <div class="clock-card">
          <app-icon name="clock" [size]="22" />
          @if (today(); as record) {
            @if (record.checkOutUtc) {
              <div><small>Done for today</small><br /><b>{{ record.hoursWorked }} h worked</b></div>
            } @else {
              <div><small>Checked in at</small><br /><b>{{ record.checkInUtc | date: 'shortTime' }}</b></div>
              <button class="small" (click)="checkOut(employeeId)">Check out</button>
            }
          } @else {
            <div><small>Not checked in</small><br /><b>Start your day</b></div>
            <button class="small" (click)="checkIn(employeeId)">Check in</button>
          }
        </div>
      }
    </section>
    @if (error()) { <p class="error">{{ error() }}</p> }

    <div class="stats">
      @if (auth.user()?.employeeId) {
        <div class="stat"><span class="stat-icon"><app-icon name="leave" /></span>
          <div><div class="stat-label">{{ mainBalance()?.leaveType ?? 'Leave' }} left</div><div class="stat-value">{{ mainBalance()?.remaining ?? '—' }}</div><div class="stat-note">days this year</div></div></div>
        <div class="stat"><span class="stat-icon amber"><app-icon name="clock" /></span>
          <div><div class="stat-label">Pending requests</div><div class="stat-value">{{ pending() }}</div><div class="stat-note">waiting for approval</div></div></div>
      }
      @if (auth.isManagerOrAdmin()) {
        <div class="stat"><span class="stat-icon green"><app-icon name="users" /></span>
          <div><div class="stat-label">Active employees</div><div class="stat-value">{{ employeeCount() }}</div><div class="stat-note">in the company</div></div></div>
        <div class="stat"><span class="stat-icon rose"><app-icon name="check" /></span>
          <div><div class="stat-label">Checked in today</div><div class="stat-value">{{ presentToday() }}</div><div class="stat-note">of {{ employeeCount() }} people</div></div></div>
      }
    </div>

    @if (survey(); as sv) {
      <a class="card survey-prompt" routerLink="/surveys">
        <span class="stat-icon amber"><app-icon name="poll" /></span>
        <span><b>Quick anonymous survey</b><small>{{ sv.question }}</small></span><app-icon name="arrow" />
      </a>
    }

    <div class="grid wide-first">
      <section class="card">
        <div class="card-head"><h3>Announcements</h3><a routerLink="/news" class="small">All →</a></div>
        @for (a of news(); track a.id) {
          <div class="news-line"><span class="cat" [attr.data-cat]="a.category">{{ a.category }}</span>
            <div><b>{{ a.title }}</b><p class="muted">{{ a.body }}</p><small class="muted">{{ a.publishedAtUtc | date: 'MMM d' }}</small></div></div>
        } @empty { <p class="muted">No news yet.</p> }
      </section>
      <section class="card">
        <div class="card-head"><h3>Celebrations in {{ now | date: 'MMMM' }}</h3></div>
        @for (c of celebrations(); track c.key) {
          <div class="celebration"><span class="avatar sm">{{ c.initials }}</span>
            <div><b>{{ c.name }}</b><small class="muted">{{ c.what }} · {{ c.day }}</small></div><span>{{ c.emoji }}</span></div>
        } @empty { <p class="muted">No birthdays or work anniversaries this month.</p> }
      </section>
    </div>

    <p class="section-title">Quick actions</p>
    <div class="quick">
      @if (auth.user()?.employeeId) {
        <a routerLink="/leaves"><span class="stat-icon"><app-icon name="plus" /></span><span>Request leave<small>Pick a leave type and dates</small></span></a>
        <a routerLink="/payslips"><span class="stat-icon green"><app-icon name="wallet" /></span><span>My payslips<small>Download PDFs</small></span></a>
        <a routerLink="/reviews"><span class="stat-icon amber"><app-icon name="star" /></span><span>My reviews<small>Feedback from your manager</small></span></a>
      }
      <a routerLink="/calendar"><span class="stat-icon"><app-icon name="calendar" /></span><span>Team calendar<small>Who is away</small></span></a>
      @if (auth.isManagerOrAdmin()) {
        <a routerLink="/approvals"><span class="stat-icon amber"><app-icon name="check" /></span><span>Approvals<small>Leave requests to review</small></span></a>
      }
      @if (auth.isAdmin()) {
        <a routerLink="/employees"><span class="stat-icon green"><app-icon name="users" /></span><span>Hire someone<small>Add an employee</small></span></a>
        <a routerLink="/payroll"><span class="stat-icon rose"><app-icon name="payroll" /></span><span>Run payroll<small>Monthly salaries</small></span></a>
        <a routerLink="/reports"><span class="stat-icon"><app-icon name="chart" /></span><span>Reports<small>Headcount, leave, payroll</small></span></a>
      }
    </div>
  `,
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
