import { Component, OnInit, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ApiService, errorMessage } from '../../../core/api.service';
import { AuthService } from '../../../core/auth.service';
import { Survey, SurveyResults } from '../../../core/models';
import { IconComponent } from '../../../shared/icon/icon';
import { AlertsComponent } from '../../../shared/alerts/alerts';
import { PageHeaderComponent } from '../../../shared/page-header/page-header';

@Component({
  selector: 'app-surveys',
  imports: [PageHeaderComponent, AlertsComponent, FormsModule, DatePipe, IconComponent],
  templateUrl: './surveys.html',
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
