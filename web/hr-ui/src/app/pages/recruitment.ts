import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ApiService, errorMessage } from '../core/api.service';
import { AuthService } from '../core/auth.service';
import { Candidate, CandidateStage, Department, Employee, EmploymentType, JobSummary, PIPELINE, LookupItem } from '../core/models';
import { humanize } from '../core/lookups';
import { IconComponent } from '../ui/icon';

@Component({
  selector: 'app-recruitment',
  imports: [FormsModule, RouterLink, IconComponent],
  template: `
    <div class="page-head">
      <div><h2>Recruitment</h2><p>Open positions and the hiring pipeline. Candidates apply on the public <a routerLink="/careers">careers page</a>.</p></div>
      @if (auth.isAdmin()) { <button (click)="showNew.set(!showNew())"><app-icon name="plus" [size]="16" /> New job opening</button> }
    </div>

    @if (message()) { <p class="success">{{ message() }}</p> }
    @if (error()) { <p class="error">{{ error() }}</p> }

    @if (showNew()) {
      <form class="card" (ngSubmit)="createJob()">
        <h3>New job opening</h3>
        <div class="row">
          <label>Title <input name="title" [(ngModel)]="job.title" required maxlength="100" /></label>
          <label>Department
            <select name="dep" [(ngModel)]="job.departmentId" required>
              @for (d of departments(); track d.id) { <option [value]="d.id">{{ d.name }}</option> }
            </select>
          </label>
          <label>Location <input name="loc" [(ngModel)]="job.location" required maxlength="100" placeholder="Amman (hybrid)" /></label>
          <label>Type
            <select name="type" [(ngModel)]="job.employmentType">
              @for (t of employmentTypes(); track t.id) { <option [value]="t.name">{{ label(t.name) }}</option> }
            </select>
          </label>
        </div>
        <div class="row">
          <label>Salary from ($/month) <input name="min" type="number" min="0" [(ngModel)]="job.salaryMin" /></label>
          <label>Salary to ($/month) <input name="max" type="number" min="0" [(ngModel)]="job.salaryMax" /></label>
        </div>
        <label>Description <textarea name="desc" rows="3" [(ngModel)]="job.description" maxlength="4000"></textarea></label>
        <div class="row-end"><button type="button" class="ghost" (click)="showNew.set(false)">Cancel</button><button type="submit">Publish</button></div>
      </form>
    }

    <div class="job-tabs">
      @for (j of jobs(); track j.id) {
        <button class="job-tab" [class.active]="selected()?.id === j.id" (click)="select(j)">
          <b>{{ j.title }}</b>
          <small>{{ j.departmentName }} · {{ total(j) }} candidates @if (j.status === 'Closed') { · closed }</small>
        </button>
      } @empty {
        <div class="card empty"><app-icon name="briefcase" [size]="36" /><p>No job openings yet.</p></div>
      }
    </div>

    @if (selected(); as j) {
      <div class="toolbar">
        <span class="muted">{{ j.location }} · {{ label(j.employmentType) }} · rejected: {{ j.pipeline.Rejected }}</span>
        <span class="topbar-spacer"></span>
        @if (auth.isAdmin() && j.status === 'Open') { <button class="secondary small" (click)="closeJob(j)">Close this job</button> }
      </div>
      <div class="board">
        @for (stage of stages; track stage) {
          <section class="lane">
            <header><b>{{ stage }}</b><span class="count">{{ byStage()[stage].length }}</span></header>
            @for (c of byStage()[stage]; track c.id) {
              <div class="cand">
                <div class="cand-top"><span class="avatar sm">{{ initials(c.fullName) }}</span>
                  <div><b>{{ c.fullName }}</b><small class="muted">{{ c.email }}</small></div></div>
                <div class="stars">
                  @for (n of [1,2,3,4,5]; track n) {
                    <button class="star" [class.on]="(c.rating ?? 0) >= n" (click)="rate(c, n)" [disabled]="stage === 'Hired'" [attr.aria-label]="n + ' stars'">★</button>
                  }
                </div>
                @if (c.coverLetter) { <p class="cand-note">“{{ c.coverLetter }}”</p> }
                @if (c.notes) { <p class="cand-note"><b>Notes:</b> {{ c.notes }}</p> }
                @if (stage === 'Hired' && c.hiredEmployeeId) {
                  <a class="small" [routerLink]="['/employees', c.hiredEmployeeId]">Open employee profile →</a>
                } @else if (hiring() === c.id) {
                  <form class="hire" (ngSubmit)="hire(c)">
                    <label>Start date <input name="hd" type="date" [(ngModel)]="hireForm.hireDate" required /></label>
                    <label>Monthly salary <input name="sal" type="number" min="0" [(ngModel)]="hireForm.monthlySalary" required /></label>
                    <label>Manager
                      <select name="mgr" [(ngModel)]="hireForm.managerId">
                        <option [ngValue]="null">— none —</option>
                        @for (e of employees(); track e.id) { <option [ngValue]="e.id">{{ e.firstName }} {{ e.lastName }}</option> }
                      </select>
                    </label>
                    <div class="row-end"><button type="button" class="ghost small" (click)="hiring.set(null)">Cancel</button><button class="small" type="submit">Create employee</button></div>
                  </form>
                } @else {
                  <div class="cand-actions">
                    @if (stage === 'Offer') {
                      @if (auth.isAdmin()) { <button class="small" (click)="startHire(c)">Hire</button> }
                    } @else if (next(stage); as n) {
                      <button class="small secondary" (click)="move(c, n)">→ {{ n }}</button>
                    }
                    <button class="small ghost" (click)="reject(c)">Reject</button>
                  </div>
                }
              </div>
            } @empty { <p class="lane-empty">—</p> }
          </section>
        }
      </div>
    }
  `,
})
export class RecruitmentPage implements OnInit {
  protected readonly auth = inject(AuthService);
  private readonly api = inject(ApiService);
  readonly stages = PIPELINE;

  readonly jobs = signal<JobSummary[]>([]);
  readonly departments = signal<Department[]>([]);
  readonly employees = signal<Employee[]>([]);
  readonly selected = signal<JobSummary | null>(null);
  readonly candidates = signal<Candidate[]>([]);
  readonly showNew = signal(false);
  readonly hiring = signal<string | null>(null);
  readonly message = signal('');
  readonly error = signal('');

  job = { title: '', departmentId: '', location: '', employmentType: '' as EmploymentType, description: '', salaryMin: null as number | null, salaryMax: null as number | null };
  hireForm = { hireDate: new Date().toISOString().slice(0, 10), monthlySalary: 0, managerId: null as string | null };

  // The board: candidates grouped by stage (Rejected are not shown as a column, only counted).
  readonly byStage = computed(() => {
    const groups = Object.fromEntries(PIPELINE.map(s => [s, [] as Candidate[]])) as Record<string, Candidate[]>;
    for (const c of this.candidates()) groups[c.stage]?.push(c);
    return groups;
  });

  readonly employmentTypes = signal<LookupItem[]>([]);
  readonly label = humanize;

  async ngOnInit() {
    try {
      const [jobs, deps, emps] = await Promise.all([this.api.jobs(), this.api.departments(), this.api.employees()]);
      this.jobs.set(jobs); this.departments.set(deps); this.employees.set(emps);
      this.employmentTypes.set(await this.api.lookups('recruitment', 'EmploymentType')); // admin-managed list
      this.job.employmentType = this.employmentTypes()[0]?.name ?? '';
      // Open on the busiest open job.
      const first = [...jobs].sort((a, b) => Number(b.status === "Open") - Number(a.status === "Open") || this.total(b) - this.total(a))[0];
      if (first) await this.select(first);
    } catch (e) { this.error.set(errorMessage(e)); }
  }

  async select(j: JobSummary) { this.selected.set(j); this.hiring.set(null); this.candidates.set(await this.api.candidates(j.id)); }

  total(j: JobSummary) { return Object.values(j.pipeline).reduce((a, b) => a + b, 0); }
  next(stage: CandidateStage): CandidateStage | null { const i = PIPELINE.indexOf(stage); return i >= 0 && i < 3 ? PIPELINE[i + 1] : null; }
  initials(name: string) { return name.split(' ').map(p => p[0]).slice(0, 2).join('').toUpperCase(); }

  move(c: Candidate, stage: CandidateStage) { return this.run(() => this.api.moveCandidate(c.id, stage, null, null), `${c.fullName} moved to ${stage}.`); }
  rate(c: Candidate, n: number) { return this.run(() => this.api.moveCandidate(c.id, c.stage, n, null), ''); }
  reject(c: Candidate) {
    if (!confirm(`Reject ${c.fullName}?`)) return;
    return this.run(() => this.api.moveCandidate(c.id, 'Rejected', null, null), `${c.fullName} was rejected.`);
  }
  startHire(c: Candidate) { this.hiring.set(c.id); this.hireForm.monthlySalary = this.selected()?.salaryMin ?? 0; }
  hire(c: Candidate) {
    return this.run(() => this.api.hireCandidate(c.id, this.hireForm.hireDate, this.hireForm.monthlySalary, this.hireForm.managerId),
      `🎉 ${c.fullName} is now an employee. They got a welcome email.`);
  }

  async createJob() {
    const dep = this.departments().find(d => d.id === this.job.departmentId);
    if (!dep) { this.error.set('Choose a department.'); return; }
    await this.run(() => this.api.createJob({ ...this.job, departmentName: dep.name }), `"${this.job.title}" is published on the careers page.`);
    if (!this.error()) { this.showNew.set(false); this.job.title = ''; this.job.description = ''; }
  }
  closeJob(j: JobSummary) { return this.run(() => this.api.closeJob(j.id), `"${j.title}" is closed.`); }

  // Do the action, then reload the jobs (counts) and the board.
  private async run(action: () => Promise<unknown>, success: string) {
    this.error.set(''); this.message.set('');
    try {
      await action();
      this.hiring.set(null);
      if (success) this.message.set(success);
      const jobs = await this.api.jobs();
      this.jobs.set(jobs);
      const current = jobs.find(j => j.id === this.selected()?.id) ?? jobs[0];
      if (current) await this.select(current);
    } catch (e) { this.error.set(errorMessage(e)); }
  }
}
