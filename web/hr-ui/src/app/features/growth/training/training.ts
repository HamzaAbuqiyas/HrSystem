import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ApiService, errorMessage } from '../../../core/api.service';
import { AuthService } from '../../../core/auth.service';
import { Course, CourseCategory, Employee, Enrollment, EnrollmentState, LookupItem } from '../../../core/models';
import { AlertsComponent } from '../../../shared/alerts/alerts';
import { PageHeaderComponent } from '../../../shared/page-header/page-header';

const STATE_LABEL: Record<EnrollmentState, string> = { Assigned: 'To do', Overdue: 'Overdue', Completed: 'Completed', ExpiringSoon: 'Expires soon', Expired: 'Expired' };
const STATE_BADGE: Record<EnrollmentState, string> = { Assigned: 'info', Overdue: 'rejected', Completed: 'approved', ExpiringSoon: 'pending', Expired: 'rejected' };

@Component({
  selector: 'app-training',
  imports: [PageHeaderComponent, AlertsComponent, FormsModule, DatePipe],
  templateUrl: './training.html',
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
      if (this.auth.isManagerOrAdmin()) tasks.push(this.api.allEnrollments().then(a => this.all.set(a)), this.api.peopleIManage(this.auth.isAdmin(), this.me).then(e => this.employees.set(e)));
      await Promise.all(tasks);
    } catch (e) { this.error.set(errorMessage(e)); }
  }
}
