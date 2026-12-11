import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ApiService, errorMessage } from '../../../core/api.service';
import { AuthService } from '../../../core/auth.service';
import { Checklist, ChecklistTask, TaskOwner, TemplateTask } from '../../../core/models';
import { IconComponent } from '../../../shared/icon/icon';
import { AlertsComponent } from '../../../shared/alerts/alerts';
import { PageHeaderComponent } from '../../../shared/page-header/page-header';

@Component({
  selector: 'app-onboarding',
  imports: [PageHeaderComponent, AlertsComponent, FormsModule, DatePipe, RouterLink, IconComponent],
  templateUrl: './onboarding.html',
})
export class OnboardingPage implements OnInit {
  protected readonly auth = inject(AuthService);
  private readonly api = inject(ApiService);
  readonly owners: TaskOwner[] = ['HR', 'IT', 'Manager', 'Employee'];
  readonly today = new Date().toISOString().slice(0, 10);

  readonly tab = signal<'active' | 'all' | 'templates'>('active');
  readonly checklists = signal<Checklist[]>([]);
  readonly templates = signal<TemplateTask[]>([]);
  readonly open = signal<string[]>([]);
  readonly error = signal('');
  tpl = { kind: 'Onboarding' as 'Onboarding' | 'Offboarding', owner: 'HR' as TaskOwner, dueOffsetDays: 0, title: '' };

  readonly templatesOf = (kind: string) => this.templates().filter(t => t.kind === kind);
  tasksOf(c: Checklist, owner: TaskOwner) { return c.tasks.filter(t => t.owner === owner); }
  initials(name: string) { return name.split(' ').map(p => p[0]).slice(0, 2).join('').toUpperCase(); }
  offset(d: number) { return d === 0 ? 'on the day' : d < 0 ? `${-d} day(s) before` : `${d} day(s) after`; }
  toggleOpen(id: string) { this.open.update(o => o.includes(id) ? o.filter(x => x !== id) : [...o, id]); }
  canTick(c: Checklist, t: ChecklistTask) { return this.auth.isManagerOrAdmin() || (t.owner === 'Employee' && c.employeeId === this.auth.user()?.employeeId); }

  async ngOnInit() { await this.load(); this.open.set(this.checklists().slice(0, 1).map(c => c.id)); }
  async show(tab: 'active' | 'all' | 'templates') { this.tab.set(tab); await this.load(); }

  async tick(c: Checklist, t: ChecklistTask) {
    try {
      const updated = await this.api.toggleTask(t.id);
      this.checklists.update(list => list.map(x => x.id === updated.id ? updated : x));
    } catch (e) { this.error.set(errorMessage(e)); }
  }

  async addTemplate() {
    try { await this.api.addTemplate(this.tpl); this.tpl.title = ''; await this.load(); } catch (e) { this.error.set(errorMessage(e)); }
  }
  async removeTemplate(t: TemplateTask) {
    if (!confirm(`Remove "${t.title}" from future checklists?`)) return;
    try { await this.api.deleteTemplate(t.id); await this.load(); } catch (e) { this.error.set(errorMessage(e)); }
  }

  private async load() {
    this.error.set('');
    try {
      if (this.tab() === 'templates') this.templates.set(await this.api.templates());
      else this.checklists.set(this.auth.isManagerOrAdmin() ? await this.api.checklists(this.tab() === 'all') : await this.api.myChecklists());
    } catch (e) { this.error.set(errorMessage(e)); }
  }
}
