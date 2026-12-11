import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ApiService, errorMessage } from '../core/api.service';
import { AuthService } from '../core/auth.service';
import { Course, CourseCategory, Employee, Enrollment, EnrollmentState, LookupItem } from '../core/models';

const STATE_LABEL: Record<EnrollmentState, string> = { Assigned: 'To do', Overdue: 'Overdue', Completed: 'Completed', ExpiringSoon: 'Expires soon', Expired: 'Expired' };
const STATE_BADGE: Record<EnrollmentState, string> = { Assigned: 'info', Overdue: 'rejected', Completed: 'approved', ExpiringSoon: 'pending', Expired: 'rejected' };

@Component({
  selector: 'app-training',
  imports: [FormsModule, DatePipe],
  template: `
    <div class="page-head">
      <div><h2>Training</h2><p>Courses and certificates. Mandatory courses are assigned automatically to every new hire.</p></div>
      <div class="seg">
        @if (me) { <button [class.on]="tab() === 'mine'" (click)="tab.set('mine')">My training</button> }
        <button [class.on]="tab() === 'catalog'" (click)="tab.set('catalog')">Catalog</button>
        @if (auth.isManagerOrAdmin()) { <button [class.on]="tab() === 'compliance'" (click)="tab.set('compliance')">Compliance</button> }
      </div>
    </div>
    @if (message()) { <p class="success">{{ message() }}</p> }
    @if (error()) { <p class="error">{{ error() }}</p> }

    @switch (tab()) {
      @case ('mine') {
        <table>
          <thead><tr><th>Course</th><th>Category</th><th>Due</th><th>Status</th><th>Certificate valid until</th><th></th></tr></thead>
          <tbody>
            @for (e of mine(); track e.id) {
              <tr>
                <td><b>{{ e.courseTitle }}</b> @if (e.mandatory) { <span class="badge info">Mandatory</span> }</td>
                <td>{{ e.category }}</td><td>{{ e.dueDate ? (e.dueDate | date: 'MMM d, y') : '—' }}</td>
                <td><span class="badge" [class]="'badge ' + badge(e.state)">{{ label(e.state) }}</span></td>
                <td>{{ e.expiresOn ? (e.expiresOn | date: 'MMM d, y') : (e.completedAtUtc ? 'no expiry' : '—') }}</td>
                <td class="actions">@if (e.state === 'Assigned' || e.state === 'Overdue') { <button class="small" (click)="complete(e)">Mark completed</button> }</td>
              </tr>
            } @empty { <tr><td colspan="6" class="empty">Nothing assigned to you. Browse the catalog!</td></tr> }
          </tbody>
        </table>
      }
      @case ('catalog') {
        @if (auth.isAdmin()) {
          <details class="card"><summary><b>Add a course</b></summary>
            <form (ngSubmit)="createCourse()">
              <div class="row">
                <label>Title <input name="t" [(ngModel)]="course.title" required maxlength="200" /></label>
                <label>Category <select name="c" [(ngModel)]="course.category">@for (c of categories(); track c.id) { <option>{{ c.name }}</option> }</select></label>
                <label>Provider <input name="p" [(ngModel)]="course.provider" maxlength="100" /></label>
              </div>
              <div class="row">
                <label>Hours <input name="h" type="number" min="0.5" step="0.5" [(ngModel)]="course.durationHours" /></label>
                <label>Certificate valid (months, empty = forever) <input name="v" type="number" min="1" max="120" [(ngModel)]="course.validityMonths" /></label>
                <label class="check-label"><input name="m" type="checkbox" [(ngModel)]="course.mandatory" /> Mandatory for everyone</label>
              </div>
              <label>Description <input name="d" [(ngModel)]="course.description" maxlength="2000" /></label>
              <div class="row-end"><button type="submit">Add course</button></div>
            </form>
          </details>
        }
        <div class="course-grid">
          @for (c of courses(); track c.id) {
            <article class="card course">
              <div class="course-top"><span class="cat" [attr.data-cat]="c.category">{{ c.category }}</span>@if (c.mandatory) { <span class="badge info">Mandatory</span> }</div>
              <h3>{{ c.title }}</h3>
              <p class="muted">{{ c.description }}</p>
              <small class="muted">{{ c.provider }} · {{ c.durationHours }} h @if (c.validityMonths) { · renew every {{ c.validityMonths }} months }</small>
              <div class="course-actions">
                @if (me) { <button class="small secondary" (click)="enroll(c)">Enroll me</button> }
                @if (auth.isManagerOrAdmin()) {
                  @if (assigning() === c.id) {
                    <select [(ngModel)]="assignTo" aria-label="Employee">@for (e of employees(); track e.id) { <option [value]="e.id">{{ e.firstName }} {{ e.lastName }}</option> }</select>
                    <input type="date" [(ngModel)]="assignDue" aria-label="Due date" />
                    <button class="small" (click)="assign(c)">Assign</button>
                  } @else { <button class="small ghost" (click)="assigning.set(c.id)">Assign to…</button> }
                }
              </div>
            </article>
          }
        </div>
      }
      @case ('compliance') {
        <p class="muted">Mandatory courses per active employee. Expired or overdue certificates need action.</p>
        <div class="table-scroll">
          <table class="matrix">
            <thead><tr><th>Employee</th>@for (c of mandatoryCourses(); track c.id) { <th>{{ c.title }}</th> }<th>Compliant</th></tr></thead>
            <tbody>
              @for (row of matrix(); track row.employee.id) {
                <tr>
                  <td>{{ row.employee.firstName }} {{ row.employee.lastName }}</td>
                  @for (cell of row.cells; track $index) {
                    <td>@if (cell) { <span class="badge" [class]="'badge ' + badge(cell.state)">{{ label(cell.state) }}</span> } @else { <span class="muted">not assigned</span> }</td>
                  }
                  <td>{{ row.compliant ? '✅' : '—' }}</td>
                </tr>
              }
            </tbody>
          </table>
        </div>
      }
    }
  `,
})
export class TrainingPage implements OnInit {
  protected readonly auth = inject(AuthService);
  private readonly api = inject(ApiService);
  readonly me = this.auth.user()?.employeeId ?? null;
  readonly categories = signal<LookupItem[]>([]); // admin-managed list (Settings)

  readonly tab = signal<'mine' | 'catalog' | 'compliance'>(this.me ? 'mine' : 'catalog');
  readonly mine = signal<Enrollment[]>([]);
  readonly courses = signal<Course[]>([]);
  readonly all = signal<Enrollment[]>([]);
  readonly employees = signal<Employee[]>([]);
  readonly assigning = signal<string | null>(null);
  readonly message = signal('');
  readonly error = signal('');
  assignTo = '';
  assignDue = '';
  course = { title: '', description: '', category: '' as CourseCategory, provider: '', durationHours: 1, mandatory: false, validityMonths: null as number | null };

  readonly mandatoryCourses = computed(() => this.courses().filter(c => c.mandatory));
  // Compliance matrix: for each employee x mandatory course, the most recent enrollment.
  readonly matrix = computed(() => this.employees().map(employee => {
    const cells = this.mandatoryCourses().map(c => this.all().find(e => e.employeeId === employee.id && e.courseId === c.id) ?? null);
    return { employee, cells, compliant: cells.every(c => c && (c.state === 'Completed' || c.state === 'ExpiringSoon')) };
  }));

  label(s: EnrollmentState) { return STATE_LABEL[s]; }
  badge(s: EnrollmentState) { return STATE_BADGE[s]; }

  async ngOnInit() {
    if (this.auth.isAdmin()) {
      this.categories.set(await this.api.lookups('development', 'CourseCategory'));
      this.course.category = this.categories()[0]?.name ?? '';
    }
    await this.load();
  }

  async enroll(c: Course) { await this.run(() => this.api.enroll(c.id), `You are enrolled in "${c.title}".`); }
  async assign(c: Course) {
    const e = this.employees().find(x => x.id === this.assignTo);
    if (!e) { this.error.set('Choose an employee.'); return; }
    await this.run(() => this.api.assignCourse(c.id, e.id, `${e.firstName} ${e.lastName}`, this.assignDue || null), `"${c.title}" assigned to ${e.firstName}. They get an email.`);
  }
  async complete(e: Enrollment) { await this.run(() => this.api.completeEnrollment(e.id), `Well done! "${e.courseTitle}" is completed.`); }
  async createCourse() {
    await this.run(() => this.api.createCourse({ ...this.course, validityMonths: this.course.validityMonths || null }), `Course "${this.course.title}" added.`);
  }

  private async run(action: () => Promise<unknown>, success: string) {
    this.error.set(''); this.message.set('');
    try { await action(); this.message.set(success); this.assigning.set(null); await this.load(); } catch (e) { this.error.set(errorMessage(e)); }
  }
  private async load() {
    try {
      const tasks: Promise<unknown>[] = [this.api.courses().then(c => this.courses.set(c))];
      if (this.me) tasks.push(this.api.myTraining().then(m => this.mine.set(m)));
      if (this.auth.isManagerOrAdmin()) tasks.push(this.api.allEnrollments().then(a => this.all.set(a)), this.api.employees().then(e => this.employees.set(e)));
      await Promise.all(tasks);
    } catch (e) { this.error.set(errorMessage(e)); }
  }
}
