import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ApiService, errorMessage } from '../core/api.service';
import { AuthService } from '../core/auth.service';
import { Checklist, ChecklistTask, TaskOwner, TemplateTask } from '../core/models';
import { IconComponent } from '../ui/icon';

@Component({
  selector: 'app-onboarding',
  imports: [FormsModule, DatePipe, RouterLink, IconComponent],
  template: `
    <div class="page-head">
      <div><h2>{{ auth.isManagerOrAdmin() ? 'Onboarding & offboarding' : 'My onboarding' }}</h2>
        <p>{{ auth.isManagerOrAdmin() ? 'Checklists appear by themselves when someone is hired or leaves (events from the Employees service).' : 'Your first steps with us. Tick your own tasks when they are done.' }}</p></div>
      @if (auth.isManagerOrAdmin()) {
        <div class="seg">
          <button [class.on]="tab() === 'active'" (click)="show('active')">In progress</button>
          <button [class.on]="tab() === 'all'" (click)="show('all')">All</button>
          @if (auth.isAdmin()) { <button [class.on]="tab() === 'templates'" (click)="show('templates')">Templates</button> }
        </div>
      }
    </div>
    @if (error()) { <p class="error">{{ error() }}</p> }

    @if (tab() === 'templates') {
      <form class="card" (ngSubmit)="addTemplate()">
        <h3>Add a task to the templates</h3>
        <div class="row">
          <label>Checklist <select name="kind" [(ngModel)]="tpl.kind"><option>Onboarding</option><option>Offboarding</option></select></label>
          <label>Owner <select name="owner" [(ngModel)]="tpl.owner">@for (o of owners; track o) { <option>{{ o }}</option> }</select></label>
          <label>Due (days from the start date) <input name="off" type="number" min="-60" max="180" [(ngModel)]="tpl.dueOffsetDays" /></label>
        </div>
        <label>Task <input name="title" [(ngModel)]="tpl.title" required maxlength="200" placeholder="Order business cards" /></label>
        <div class="row-end"><button type="submit">Add</button></div>
      </form>
      @for (kind of ['Onboarding', 'Offboarding']; track kind) {
        <p class="section-title">{{ kind }}</p>
        <table>
          <thead><tr><th>Task</th><th>Owner</th><th>Due</th><th></th></tr></thead>
          <tbody>
            @for (t of templatesOf(kind); track t.id) {
              <tr><td>{{ t.title }}</td><td><span class="owner" [attr.data-owner]="t.owner">{{ t.owner }}</span></td>
                <td>{{ offset(t.dueOffsetDays) }}</td><td class="actions"><button class="small ghost" (click)="removeTemplate(t)">Remove</button></td></tr>
            }
          </tbody>
        </table>
      }
    } @else {
      @for (c of checklists(); track c.id) {
        <article class="card checklist">
          <header class="checklist-head" (click)="toggleOpen(c.id)">
            <span class="avatar sm">{{ initials(c.employeeName) }}</span>
            <div class="grow">
              <b>@if (auth.isManagerOrAdmin()) { <a [routerLink]="['/employees', c.employeeId]" (click)="$event.stopPropagation()">{{ c.employeeName }}</a> } @else { {{ c.kind }} checklist }</b>
              <small class="muted">
                <span class="badge" [class.info]="c.kind === 'Onboarding'" [class.pending]="c.kind === 'Offboarding'">{{ c.kind }}</span>
                {{ c.kind === 'Onboarding' ? 'Started' : 'Leaving' }} {{ c.startDate | date: 'MMM d, y' }}
                @if (c.overdue) { · <span class="danger-text">{{ c.overdue }} overdue</span> }
                @if (c.completedAtUtc) { · ✅ done {{ c.completedAtUtc | date: 'MMM d' }} }
              </small>
            </div>
            <div class="progress-wrap"><div class="progress"><div [style.width.%]="c.progress"></div></div><b>{{ c.progress }}%</b></div>
          </header>
          @if (open().includes(c.id)) {
            <div class="owners">
              @for (o of owners; track o) {
                @if (tasksOf(c, o).length) {
                  <div class="owner-col">
                    <p class="owner-title"><span class="owner" [attr.data-owner]="o">{{ o }}</span></p>
                    @for (t of tasksOf(c, o); track t.id) {
                      <label class="task" [class.done]="t.doneAtUtc" [class.late]="!t.doneAtUtc && t.dueDate < today">
                        <input type="checkbox" [checked]="!!t.doneAtUtc" [disabled]="!canTick(c, t)" (change)="tick(c, t)" />
                        <span>{{ t.title }}<small>due {{ t.dueDate | date: 'MMM d' }}@if (t.doneBy) { · {{ t.doneBy }} }</small></span>
                      </label>
                    }
                  </div>
                }
              }
            </div>
          }
        </article>
      } @empty {
        <div class="card empty"><app-icon name="clipboard" [size]="36" /><p>No checklists {{ tab() === 'active' ? 'in progress' : 'yet' }}.</p></div>
      }
    }
  `,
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
