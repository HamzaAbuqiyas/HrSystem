import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ApiService, errorMessage } from '../core/api.service';
import { AuthService } from '../core/auth.service';
import { Employee, Goal, KeyResult } from '../core/models';
import { IconComponent } from '../ui/icon';

interface KrForm { title: string; start: number; target: number | null; unit: string; }

@Component({
  selector: 'app-goals',
  imports: [FormsModule, IconComponent],
  template: `
    <div class="page-head">
      <div><h2>Goals</h2><p>Objectives for the quarter, each measured by 1 to 5 key results. Update the numbers as you go.</p></div>
      <div class="toolbar" style="margin:0">
        @if (auth.isManagerOrAdmin()) {
          <select [ngModel]="who()" (ngModelChange)="who.set($event); load()" aria-label="Employee">
            @if (me) { <option [ngValue]="null">My goals</option> }
            @for (e of employees(); track e.id) { @if (e.id !== me) { <option [ngValue]="e.id">{{ e.firstName }} {{ e.lastName }}</option> } }
          </select>
        }
        <select [ngModel]="period()" (ngModelChange)="period.set($event); load()" aria-label="Quarter">
          @for (p of periods; track p.label) { <option [ngValue]="p">{{ p.label }}</option> }
        </select>
        <button (click)="showNew.set(!showNew())"><app-icon name="plus" [size]="16" /> New goal</button>
      </div>
    </div>
    @if (error()) { <p class="error">{{ error() }}</p> }

    @if (showNew()) {
      <form class="card" (ngSubmit)="create()">
        <h3>New goal for {{ period().label }}</h3>
        <label>Objective <input name="title" [(ngModel)]="form.title" required maxlength="200" placeholder="Make the HR portal faster" /></label>
        <label>Why it matters <input name="desc" [(ngModel)]="form.description" maxlength="2000" /></label>
        <p class="section-title">Key results</p>
        @for (k of form.keyResults; track $index) {
          <div class="row kr-row">
            <label>Measure <input [name]="'krt' + $index" [(ngModel)]="k.title" required maxlength="200" placeholder="Page load time" /></label>
            <label>From <input [name]="'krs' + $index" type="number" [(ngModel)]="k.start" required /></label>
            <label>To <input [name]="'krg' + $index" type="number" [(ngModel)]="k.target" required /></label>
            <label>Unit <input [name]="'kru' + $index" [(ngModel)]="k.unit" maxlength="20" placeholder="ms, %, deals" /></label>
            @if (form.keyResults.length > 1) { <button type="button" class="ghost small" (click)="form.keyResults.splice($index, 1)" aria-label="Remove key result">✕</button> }
          </div>
        }
        <div class="row-end">
          @if (form.keyResults.length < 5) { <button type="button" class="secondary" (click)="form.keyResults.push(newKr())">+ Key result</button> }
          <span class="topbar-spacer"></span>
          <button type="button" class="ghost" (click)="showNew.set(false)">Cancel</button><button type="submit">Save goal</button>
        </div>
      </form>
    }

    @if (goals().length) {
      <div class="stats">
        <div class="stat"><span class="stat-icon"><app-icon name="target" /></span><div><span class="stat-label">Goals this quarter</span><b class="stat-value">{{ goals().length }}</b></div></div>
        <div class="stat"><span class="stat-icon green"><app-icon name="chart" /></span><div><span class="stat-label">Average progress</span><b class="stat-value">{{ average() }}%</b></div></div>
      </div>
    }

    <div class="goal-grid">
      @for (g of goals(); track g.id) {
        <article class="card goal">
          <header>
            <div><h3>{{ g.title }}</h3>@if (g.description) { <p class="muted">{{ g.description }}</p> }</div>
            <div class="ring" [style.--p]="g.progress"><span>{{ g.progress }}%</span></div>
          </header>
          @for (k of g.keyResults; track k.id) {
            <div class="kr">
              <div class="kr-top"><span>{{ k.title }}</span><small class="muted">{{ k.start }} → {{ k.target }} {{ k.unit }}</small></div>
              <div class="kr-bottom">
                <div class="progress"><div [style.width.%]="k.progress"></div></div>
                <input type="number" [value]="k.current" (change)="update(k, $event)" [attr.aria-label]="'Current value of ' + k.title" />
                <small>{{ k.unit }}</small>
              </div>
            </div>
          }
          <div class="row-end"><button class="ghost small" (click)="remove(g)">Delete goal</button></div>
        </article>
      } @empty {
        <div class="card empty"><app-icon name="target" [size]="36" /><p>No goals for {{ period().label }} yet.</p></div>
      }
    </div>
  `,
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
      const list = await this.api.employees();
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
