import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ApiService, errorMessage } from '../core/api.service';
import { AuthService } from '../core/auth.service';
import { Employee, Review } from '../core/models';

const now = new Date();
const CURRENT_QUARTER = Math.floor(now.getMonth() / 3) + 1;

@Component({
  selector: 'app-reviews',
  imports: [FormsModule, DatePipe],
  template: `
    <h2>Performance reviews</h2>
    @if (message()) { <p class="success">{{ message() }}</p> }
    @if (error()) { <p class="error">{{ error() }}</p> }

    @if (auth.user()?.employeeId) {
      <h3>My reviews</h3>
      <div class="review-list">
        @for (r of mine(); track r.id) {
          <article class="card review">
            <header class="review-head">
              <b>Q{{ r.quarter }} {{ r.year }}</b>
              <span class="stars" [attr.aria-label]="r.rating + ' out of 5'">{{ stars(r.rating) }}</span>
              <span class="badge" [class.approved]="r.status === 'Acknowledged'" [class.pending]="r.status === 'Submitted'">{{ r.status }}</span>
            </header>
            <p class="muted">By {{ r.reviewerName }} · {{ r.submittedAtUtc | date: 'mediumDate' }}</p>
            <p><b>Strengths</b><br />{{ r.strengths }}</p>
            @if (r.improvements) { <p><b>To improve</b><br />{{ r.improvements }}</p> }
            @if (r.goals) { <p><b>Goals</b><br />{{ r.goals }}</p> }
            @if (r.status === 'Submitted') {
              <form class="row" (ngSubmit)="acknowledge(r)">
                <input name="c{{ r.id }}" placeholder="Your comment (optional)" [(ngModel)]="comments[r.id]" />
                <button type="submit" class="small">I've read it</button>
              </form>
            } @else if (r.employeeComment) {
              <p class="muted">Your comment: “{{ r.employeeComment }}”</p>
            }
          </article>
        } @empty { <p class="muted">No reviews yet.</p> }
      </div>
    }

    @if (auth.isManagerOrAdmin()) {
      <h3>{{ auth.isAdmin() ? 'All employees' : 'My team' }}</h3>
      <form class="card toolbar" (ngSubmit)="start()">
        <select name="emp" [(ngModel)]="newEmployeeId" required>
          <option value="" disabled>Choose an employee…</option>
          @for (e of team(); track e.id) { <option [value]="e.id">{{ e.firstName }} {{ e.lastName }} — {{ e.jobTitle }}</option> }
        </select>
        <select name="q" [(ngModel)]="newQuarter">@for (q of [1, 2, 3, 4]; track q) { <option [ngValue]="q">Q{{ q }}</option> }</select>
        <input name="y" type="number" [(ngModel)]="newYear" style="width: 6rem" />
        <button type="submit" class="small" [disabled]="!newEmployeeId">Start review</button>
      </form>

      <table>
        <thead><tr><th>Employee</th><th>Quarter</th><th>Rating</th><th>Status</th><th></th></tr></thead>
        <tbody>
          @for (r of teamReviews(); track r.id) {
            <tr [class.selected]="editing()?.id === r.id">
              <td>{{ r.employeeName }}</td><td>Q{{ r.quarter }} {{ r.year }}</td><td class="stars">{{ stars(r.rating) }}</td>
              <td><span class="badge" [class.approved]="r.status === 'Acknowledged'" [class.pending]="r.status === 'Submitted'">{{ r.status }}</span></td>
              <td><button class="small secondary" (click)="edit(r)">{{ r.status === 'Draft' ? 'Write' : 'View' }}</button></td>
            </tr>
          } @empty { <tr><td colspan="5" class="muted">No reviews yet. Start one above.</td></tr> }
        </tbody>
      </table>

      @if (editing(); as r) {
        <section class="card">
          <h3>{{ r.employeeName }} — Q{{ r.quarter }} {{ r.year }}</h3>
          @if (r.status === 'Draft') {
            <form class="form" (ngSubmit)="save(false)">
              <label>Rating
                <select name="rating" [(ngModel)]="draft.rating">
                  <option [ngValue]="null">—</option>
                  @for (n of [5, 4, 3, 2, 1]; track n) { <option [ngValue]="n">{{ stars(n) }} ({{ labels[n] }})</option> }
                </select>
              </label>
              <label>Strengths <textarea name="s" rows="3" [(ngModel)]="draft.strengths"></textarea></label>
              <label>To improve <textarea name="i" rows="3" [(ngModel)]="draft.improvements"></textarea></label>
              <label>Goals for next quarter <textarea name="g" rows="3" [(ngModel)]="draft.goals"></textarea></label>
              <div class="row">
                <button type="submit" class="secondary">Save draft</button>
                <button type="button" (click)="save(true)">Submit to {{ r.employeeName }}</button>
              </div>
            </form>
          } @else {
            <p class="stars">{{ stars(r.rating) }}</p>
            <p><b>Strengths</b><br />{{ r.strengths }}</p>
            @if (r.improvements) { <p><b>To improve</b><br />{{ r.improvements }}</p> }
            @if (r.goals) { <p><b>Goals</b><br />{{ r.goals }}</p> }
            <p class="muted">{{ r.employeeComment ? 'Employee comment: “' + r.employeeComment + '”' : r.status === 'Submitted' ? 'Not acknowledged yet.' : '' }}</p>
          }
        </section>
      }
    }
  `,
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
        this.employees.set(await this.api.employees());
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
