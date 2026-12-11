import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ApiService, errorMessage } from '../../../core/api.service';
import { AuthService } from '../../../core/auth.service';
import { Candidate, CandidateStage, Department, Employee, EmploymentType, JobSummary, PIPELINE, LookupItem } from '../../../core/models';
import { humanize } from '../../../core/lookups';
import { IconComponent } from '../../../shared/icon/icon';
import { AlertsComponent } from '../../../shared/alerts/alerts';
import { PageHeaderComponent } from '../../../shared/page-header/page-header';

@Component({
  selector: 'app-recruitment',
  imports: [PageHeaderComponent, AlertsComponent, FormsModule, RouterLink, IconComponent],
  templateUrl: './recruitment-board.html',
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
