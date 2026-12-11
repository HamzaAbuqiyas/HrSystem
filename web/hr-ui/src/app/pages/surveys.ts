import { Component, OnInit, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ApiService, errorMessage } from '../core/api.service';
import { AuthService } from '../core/auth.service';
import { Survey, SurveyResults } from '../core/models';
import { IconComponent } from '../ui/icon';

@Component({
  selector: 'app-surveys',
  imports: [FormsModule, DatePipe, IconComponent],
  template: `
    <div class="page-head"><div><h2>Pulse surveys</h2>
      <p>🔒 Anonymous: we store <i>that</i> you answered and <i>what</i> was answered in two separate places that can't be linked. Results show only from {{ threshold }} answers.</p></div></div>
    @if (message()) { <p class="success">{{ message() }}</p> }
    @if (error()) { <p class="error">{{ error() }}</p> }

    @if (auth.isAdmin()) {
      <form class="card" (ngSubmit)="create()">
        <h3>New survey</h3>
        <div class="row">
          <label style="flex:3">Question <input name="q" [(ngModel)]="form.question" required maxlength="300" /></label>
          <label>Scale <select name="k" [(ngModel)]="form.kind"><option value="ENps">eNPS (0-10)</option><option value="Rating">Rating (1-5)</option></select></label>
          <label>Open for (days) <input name="d" type="number" min="1" max="60" [(ngModel)]="form.openDays" /></label>
        </div>
        <div class="row-end"><button type="submit">Launch</button></div>
      </form>
    }

    @for (s of surveys(); track s.id) {
      <article class="card survey">
        <div class="news-top">
          <span class="badge" [class.approved]="s.isOpen" [class.rejected]="!s.isOpen">{{ s.isOpen ? 'Open until ' + (s.closesOn | date: 'MMM d') : 'Closed' }}</span>
          <small class="muted">{{ s.responses }} answer{{ s.responses === 1 ? '' : 's' }}</small>
          <span class="topbar-spacer"></span>
          @if (auth.isAdmin()) {
            <button class="ghost small" (click)="loadResults(s)">Results</button>
            @if (s.isOpen) { <button class="ghost small" (click)="close(s)">Close</button> }
          }
        </div>
        <h3>{{ s.question }}</h3>

        @if (s.isOpen && !s.answered && me) {
          <div class="scale" role="radiogroup" [attr.aria-label]="s.question">
            @for (n of range(s); track n) {
              <button type="button" role="radio" [attr.aria-checked]="picked()[s.id] === n" [class.on]="picked()[s.id] === n" (click)="pick(s, n)">{{ n }}</button>
            }
          </div>
          @if (s.kind === 'ENps') { <div class="scale-legend"><small>Not likely</small><small>Very likely</small></div> }
          <div class="row"><input placeholder="Anything to add? (optional, anonymous)" maxlength="1000" [(ngModel)]="comments[s.id]" /><button (click)="answer(s)" [disabled]="picked()[s.id] === undefined">Send</button></div>
        } @else if (s.answered) {
          <p class="success">Thanks, your answer was recorded anonymously.</p>
        }

        @if (results()[s.id]; as r) {
          @if (r.hidden) {
            <p class="muted">🔒 Only {{ r.responses }} answer(s): results appear from {{ r.threshold }} answers to protect anonymity.</p>
          } @else {
            <div class="results">
              <div class="kpi-row">
                @if (r.enps !== null && r.enps !== undefined) { <div class="kpi-tile"><small>eNPS</small><b>{{ r.enps > 0 ? '+' : '' }}{{ r.enps }}</b><small>from -100 to +100</small></div> }
                <div class="kpi-tile"><small>Average</small><b>{{ r.average }}</b><small>{{ r.responses }} answers</small></div>
              </div>
              <div class="dist" role="img" [attr.aria-label]="'Answers per score'">
                @for (d of r.distribution; track d.score) {
                  <div class="dist-col" [title]="d.count + ' answer(s) gave ' + d.score">
                    <div class="dist-bar" [style.height.%]="pct(d.count, r)"></div><small>{{ d.score }}</small>
                  </div>
                }
              </div>
              @if (r.comments?.length) { <p class="section-title">Comments</p> @for (c of r.comments; track $index) { <p class="quote">“{{ c }}”</p> } }
            </div>
          }
        }
      </article>
    } @empty { <div class="card empty"><app-icon name="poll" [size]="36" /><p>No surveys yet.</p></div> }
  `,
})
export class SurveysPage implements OnInit {
  protected readonly auth = inject(AuthService);
  private readonly api = inject(ApiService);
  readonly me = this.auth.user()?.employeeId ?? null;
  readonly threshold = 3;
  readonly surveys = signal<Survey[]>([]);
  readonly picked = signal<Record<string, number>>({});
  readonly results = signal<Record<string, SurveyResults>>({});
  readonly message = signal('');
  readonly error = signal('');
  comments: Record<string, string> = {};
  form = { question: 'How likely are you to recommend our company as a place to work?', kind: 'ENps' as 'ENps' | 'Rating', openDays: 14 };

  range(s: Survey) { return Array.from({ length: s.maxScore - s.minScore + 1 }, (_, i) => s.minScore + i); }
  pick(s: Survey, n: number) { this.picked.update(p => ({ ...p, [s.id]: n })); }
  pct(count: number, r: SurveyResults) { const max = Math.max(1, ...(r.distribution ?? []).map(d => d.count)); return count * 100 / max; }

  async ngOnInit() { await this.load(); }

  async answer(s: Survey) {
    await this.run(() => this.api.answerSurvey(s.id, this.picked()[s.id], this.comments[s.id] || null), 'Thank you! Your answer is anonymous.');
  }
  async create() { await this.run(() => this.api.createSurvey(this.form.question, this.form.kind, this.form.openDays), 'Survey launched.'); }
  async close(s: Survey) { await this.run(() => this.api.closeSurvey(s.id), 'Survey closed.'); }
  async loadResults(s: Survey) {
    try { const r = await this.api.surveyResults(s.id); this.results.update(x => ({ ...x, [s.id]: r })); } catch (e) { this.error.set(errorMessage(e)); }
  }

  private async run(action: () => Promise<unknown>, success: string) {
    this.error.set(''); this.message.set('');
    try { await action(); this.message.set(success); await this.load(); } catch (e) { this.error.set(errorMessage(e)); }
  }
  private async load() { try { this.surveys.set(await this.api.surveys()); } catch (e) { this.error.set(errorMessage(e)); } }
}
