import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ApiService, errorMessage } from '../../../core/api.service';
import { AuthService } from '../../../core/auth.service';
import { Employee, Review } from '../../../core/models';
import { AlertsComponent } from '../../../shared/alerts/alerts';
import { PageHeaderComponent } from '../../../shared/page-header/page-header';

const now = new Date();
const CURRENT_QUARTER = Math.floor(now.getMonth() / 3) + 1;

@Component({
  selector: 'app-reviews',
  imports: [PageHeaderComponent, AlertsComponent, FormsModule, DatePipe],
  templateUrl: './reviews.html',
})
export class ReviewsPage implements OnInit {
  protected readonly auth = inject(AuthService);
  private readonly api = inject(ApiService);

  readonly labels: Record<number, string> = { 1: 'needs improvement', 2: 'below expectations', 3: 'meets expectations', 4: 'exceeds expectations', 5: 'outstanding' };
  readonly mine = signal<Review[]>([]);
  readonly teamReviews = signal<Review[]>([]);
  readonly employees = signal<Employee[]>([]);
  readonly editing = signal<Review | null>(null);
  readonly error = signal('');
  readonly message = signal('');

  // Managers review their direct reports; an admin can review anyone (but not themself).
  readonly team = computed(() => this.employees().filter(e =>
    e.id !== this.auth.user()?.employeeId && (this.auth.isAdmin() || e.managerId === this.auth.user()?.employeeId)));

  comments: Record<string, string> = {};
  draft = { rating: null as number | null, strengths: '', improvements: '', goals: '' };
  newEmployeeId = '';
  newQuarter = CURRENT_QUARTER;
  newYear = now.getFullYear();

  async ngOnInit() { await this.load(); }

  stars(rating: number | null) { return rating ? '★'.repeat(rating) + '☆'.repeat(5 - rating) : '—'; }

  edit(r: Review) {
    this.editing.set(r);
    this.draft = { rating: r.rating, strengths: r.strengths, improvements: r.improvements, goals: r.goals };
  }

  async start() {
    await this.run(async () => {
      const review = await this.api.startReview(this.newEmployeeId, this.newYear, this.newQuarter);
      this.newEmployeeId = '';
      this.edit(review);
    });
  }

  async save(submit: boolean) {
    const r = this.editing();
    if (!r) return;
    if (submit && !confirm(`Submit this review? ${r.employeeName} will see it and it can't be changed any more.`)) return;
    await this.run(async () => {
      await this.api.writeReview(r.id, this.draft);
      if (submit) await this.api.submitReview(r.id);
      this.message.set(submit ? `Review submitted: ${r.employeeName} got an email.` : 'Draft saved.');
      this.editing.set(this.teamReviews().find(x => x.id === r.id) ?? null);
    });
  }

  async acknowledge(r: Review) {
    await this.run(async () => {
      await this.api.acknowledgeReview(r.id, this.comments[r.id] ?? '');
      this.message.set('Thanks, your manager can see that you read it.');
    });
  }

  private async load() {
    try {
      if (this.auth.user()?.employeeId) this.mine.set(await this.api.myReviews());
      if (this.auth.isManagerOrAdmin()) {
        this.teamReviews.set(await this.api.teamReviews());
        this.employees.set(await this.api.peopleIManage(this.auth.isAdmin(), this.auth.user()?.employeeId));
      }
    } catch (e) { this.error.set(errorMessage(e)); }
  }

  private async run(action: () => Promise<void>) {
    this.error.set(''); this.message.set('');
    try {
      await action();
      await this.load();
      const current = this.editing();
      if (current) this.editing.set(this.teamReviews().find(x => x.id === current.id) ?? null);
    } catch (e) { this.error.set(errorMessage(e)); }
  }
}
