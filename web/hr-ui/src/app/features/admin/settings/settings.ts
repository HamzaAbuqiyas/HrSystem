import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ApiService, errorMessage } from '../../../core/api.service';
import { humanize } from '../../../core/lookups';
import { LeaveTypeInfo, LookupItem, Setting } from '../../../core/models';
import { AlertsComponent } from '../../../shared/alerts/alerts';
import { PageHeaderComponent } from '../../../shared/page-header/page-header';

// Which admin-managed lists exist. The KINDS are part of the program; their ITEMS are data in each service's database.
const LISTS = [
  { service: 'expenses', kind: 'ExpenseCategory', title: 'Expense categories' },
  { service: 'assets', kind: 'AssetType', title: 'Equipment types' },
  { service: 'recruitment', kind: 'EmploymentType', title: 'Employment types' },
  { service: 'development', kind: 'CourseCategory', title: 'Course categories' },
  { service: 'engagement', kind: 'AnnouncementCategory', title: 'Announcement categories' },
  { service: 'employees', kind: 'DocumentCategory', title: 'Document categories' },
];
const RULE_SERVICES = [
  { service: 'payroll', title: 'Payroll' },
  { service: 'expenses', title: 'Expenses' },
  { service: 'development', title: 'Training' },
  { service: 'engagement', title: 'Surveys' },
];
const DAYS = ['Sunday', 'Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday'];

interface ListState { service: string; kind: string; title: string; items: LookupItem[]; newName: string; }
interface RuleGroup { service: string; title: string; settings: (Setting & { draft: string })[]; }

// Admin → Settings: everything the business changes WITHOUT a developer. Each value lives in its own service's database.
@Component({
  selector: 'app-settings',
  imports: [FormsModule, RouterLink, PageHeaderComponent, AlertsComponent],
  templateUrl: './settings.html',
  styleUrl: './settings.css',
})
export class SettingsPage implements OnInit {
  private readonly api = inject(ApiService);

  readonly tab = signal<'leave' | 'lists' | 'rules'>('leave');
  readonly error = signal('');
  readonly message = signal('');
  readonly leaveTypes = signal<LeaveTypeInfo[]>([]);
  readonly weekend = signal<string[]>([]);
  readonly lists = signal<ListState[]>([]);
  readonly rules = signal<RuleGroup[]>([]);
  readonly days = DAYS;
  readonly label = humanize;
  newType: LeaveTypeInfo = { name: '', daysPerYear: 0, isPaid: true, isActive: true };

  async ngOnInit() {
    await this.run(async () => {
      // Each list/setting lives in its own service: load them all in parallel.
      const [types, week, lists, rules] = await Promise.all([
        this.api.leaveTypes(true),
        this.api.workWeek(),
        Promise.all(LISTS.map(async l => ({ ...l, items: await this.api.lookups(l.service, l.kind, true), newName: '' }))),
        Promise.all(RULE_SERVICES.map(async r => ({ ...r, settings: (await this.api.settings(r.service)).map(s => ({ ...s, draft: s.value })) }))),
      ]);
      this.leaveTypes.set(types);
      this.weekend.set(week.weekendDays);
      this.lists.set(lists);
      this.rules.set(rules);
    });
  }

  // Switching tab clears the last message (it belonged to the other tab).
  show(tab: 'leave' | 'lists' | 'rules') {
    this.tab.set(tab); this.error.set(''); this.message.set('');
  }

  saveLeaveType(t: LeaveTypeInfo) {
    return this.run(() => this.api.updateLeaveType(t.name, t), `${t.name} saved.`);
  }

  addLeaveType() {
    return this.run(async () => {
      const created = await this.api.createLeaveType(this.newType);
      this.leaveTypes.update(list => [...list, created]);
      this.newType = { name: '', daysPerYear: 0, isPaid: true, isActive: true };
    }, 'Leave type added.');
  }

  toggleWeekend(day: string) {
    this.weekend.update(w => w.includes(day) ? w.filter(d => d !== day) : [...w, day]);
  }

  saveWeekend() {
    return this.run(() => this.api.setWorkWeek(this.weekend()), 'Work week saved.');
  }

  toggleItem(list: ListState, item: LookupItem) {
    const turningOn = !item.isActive;
    return this.run(async () => {
      const saved = await this.api.updateLookup(list.service, { ...item, isActive: turningOn });
      item.isActive = saved.isActive;
    }, `${humanize(item.name)} ${turningOn ? 'is offered again' : 'is no longer offered'}.`);
  }

  addItem(list: ListState) {
    return this.run(async () => {
      const created = await this.api.addLookup(list.service, list.kind, list.newName);
      list.items = [...list.items, created];
      list.newName = '';
    }, 'Added.');
  }

  saveSetting(group: RuleGroup, s: Setting & { draft: string }) {
    return this.run(async () => {
      const saved = await this.api.updateSetting(group.service, s.key, s.draft);
      s.value = s.draft = saved.value;
    }, 'Setting saved.');
  }

  private async run(action: () => Promise<unknown>, success = '') {
    this.error.set(''); this.message.set('');
    try { await action(); this.message.set(success); } catch (e) { this.error.set(errorMessage(e)); }
  }
}
