import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ApiService, errorMessage } from '../../../core/api.service';
import { AuthService } from '../../../core/auth.service';
import { Employee, Goal, KeyResult } from '../../../core/models';
import { IconComponent } from '../../../shared/icon/icon';
import { AlertsComponent } from '../../../shared/alerts/alerts';
import { StatCardComponent } from '../../../shared/stat-card/stat-card';
import { PageHeaderComponent } from '../../../shared/page-header/page-header';

interface KrForm { title: string; start: number; target: number | null; unit: string; }

@Component({
  selector: 'app-goals',
  imports: [PageHeaderComponent, StatCardComponent, AlertsComponent, FormsModule, IconComponent],
  templateUrl: './goals.html',
})
export class GoalsPage implements OnInit {
  protected readonly auth = inject(AuthService);
  private readonly api = inject(ApiService);
  readonly me = this.auth.user()?.employeeId ?? null;
  readonly periods = GoalsPage.quarters();

  readonly employees = signal<Employee[]>([]);
  readonly who = signal<string | null>(this.me);
  readonly period = signal(this.periods[1]);
  readonly goals = signal<Goal[]>([]);
  readonly showNew = signal(false);
  readonly error = signal('');
  readonly average = computed(() => Math.round(this.goals().reduce((a, g) => a + g.progress, 0) / Math.max(1, this.goals().length)));
  form = { title: '', description: '', keyResults: [this.newKr()] };

  newKr(): KrForm { return { title: '', start: 0, target: null, unit: '' }; }

  // Previous, current and next quarter.
  private static quarters() {
    const now = new Date(), q = Math.floor(now.getMonth() / 3) + 1;
    return [-1, 0, 1].map(d => {
      const index = now.getFullYear() * 4 + (q - 1) + d, year = Math.floor(index / 4), quarter = (index % 4) + 1;
      return { year, quarter, label: `Q${quarter} ${year}` };
    });
  }

  async ngOnInit() {
    if (this.auth.isManagerOrAdmin()) {
      const list = await this.api.peopleIManage(this.auth.isAdmin(), this.auth.user()?.employeeId); // managers: their team only
      this.employees.set(list);
      if (!this.me && list.length) this.who.set(list[0].id);
    }
    await this.load();
  }

  async load() {
    this.error.set('');
    try {
      const target = this.who();
      this.goals.set(await this.api.goals(target === this.me ? null : target, this.period().year, this.period().quarter));
    } catch (e) { this.error.set(errorMessage(e)); }
  }

  async create() {
    try {
      await this.api.createGoal({
        employeeId: this.who(), title: this.form.title, description: this.form.description || null, year: this.period().year, quarter: this.period().quarter,
        keyResults: this.form.keyResults.map(k => ({ title: k.title, start: Number(k.start), target: Number(k.target), unit: k.unit || null }))
      });
      this.form = { title: '', description: '', keyResults: [this.newKr()] };
      this.showNew.set(false);
      await this.load();
    } catch (e) { this.error.set(errorMessage(e)); }
  }

  async update(k: KeyResult, event: Event) {
    const value = Number((event.target as HTMLInputElement).value);
    try {
      const updated = await this.api.updateKeyResult(k.id, value);
      this.goals.update(list => list.map(g => g.id === updated.id ? updated : g));
    } catch (e) { this.error.set(errorMessage(e)); }
  }

  async remove(g: Goal) {
    if (!confirm(`Delete the goal "${g.title}"?`)) return;
    try { await this.api.deleteGoal(g.id); await this.load(); } catch (e) { this.error.set(errorMessage(e)); }
  }
}
