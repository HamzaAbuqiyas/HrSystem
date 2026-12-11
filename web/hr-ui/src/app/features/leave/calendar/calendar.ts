import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ApiService, errorMessage } from '../../../core/api.service';
import { AuthService } from '../../../core/auth.service';
import { Department, EmployeeName, Holiday, LeaveCalendar, LeaveTypeInfo } from '../../../core/models';
import { seriesColor } from '../../../core/leave-types';
import { AlertsComponent } from '../../../shared/alerts/alerts';
import { PageHeaderComponent } from '../../../shared/page-header/page-header';

interface Chip { name: string; type: string; status: string; }
interface Day { date: string; day: number; inMonth: boolean; weekend: boolean; today: boolean; holiday?: string; chips: Chip[]; }

const DAY_NAMES = ['Sunday', 'Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday'];

@Component({
  selector: 'app-calendar',
  imports: [PageHeaderComponent, AlertsComponent, FormsModule],
  templateUrl: './calendar.html',
})
export class CalendarPage implements OnInit {
  protected readonly auth = inject(AuthService);
  private readonly api = inject(ApiService);

  readonly dayHeaders = DAY_NAMES.map(d => d.slice(0, 3));
  readonly month = signal(startOfMonth(new Date()));
  readonly data = signal<LeaveCalendar | null>(null);
  readonly employees = signal<EmployeeName[]>([]); // only the people on leave in the months we have seen
  readonly departments = signal<Department[]>([]);
  readonly holidays = signal<Holiday[]>([]);
  readonly departmentId = signal('');
  readonly error = signal('');
  readonly year = computed(() => this.month().getFullYear());
  readonly monthLabel = computed(() => this.month().toLocaleDateString('en', { month: 'long', year: 'numeric' }));

  newHolidayDate = '';
  newHolidayName = '';

  // The grid: always full weeks (Sunday -> Saturday) around the month.
  readonly days = computed<Day[]>(() => {
    const first = this.month();
    const start = addDays(first, -first.getDay());
    const last = new Date(first.getFullYear(), first.getMonth() + 1, 0);
    const end = addDays(last, 6 - last.getDay());
    const data = this.data();
    const people = new Map(this.employees().map(e => [e.id, e]));
    const weekend = new Set(data?.weekendDays ?? []);
    const holidays = new Map((data?.holidays ?? []).map(h => [h.date, h.name]));
    const today = iso(new Date());

    const result: Day[] = [];
    for (let d = start; d <= end; d = addDays(d, 1)) {
      const date = iso(d);
      const chips = (data?.leaves ?? [])
        .filter(l => l.startDate <= date && l.endDate >= date)
        .map(l => ({ leave: l, person: people.get(l.employeeId) }))
        .filter(x => !this.departmentId() || x.person?.departmentId === this.departmentId())
        .map(x => ({ name: x.person ? x.person.firstName + ' ' + x.person.lastName[0] + '.' : 'Former employee', type: x.leave.type, status: x.leave.status }));
      result.push({
        date, day: d.getDate(), inMonth: d.getMonth() === first.getMonth(), weekend: weekend.has(DAY_NAMES[d.getDay()]),
        today: date === today, holiday: holidays.get(date), chips,
      });
    }
    return result;
  });

  async ngOnInit() {
    try {
      this.types.set(await this.api.leaveTypes(true)); // incl. switched-off types (old leaves still use them)
      this.departments.set(await this.api.departments());
    } catch (e) { this.error.set(errorMessage(e)); }
    await this.load();
  }

  readonly types = signal<LeaveTypeInfo[]>([]);
  color(type: string) { return seriesColor(this.types().findIndex(t => t.name === type)); }

  async move(months: number) {
    const m = this.month();
    this.month.set(new Date(m.getFullYear(), m.getMonth() + months, 1));
    await this.load();
  }

  async goToday() { this.month.set(startOfMonth(new Date())); await this.load(); }

  async addHoliday() {
    try {
      await this.api.addHoliday(this.newHolidayDate, this.newHolidayName);
      this.newHolidayDate = ''; this.newHolidayName = '';
      await this.load();
    } catch (e) { this.error.set(errorMessage(e)); }
  }

  async removeHoliday(h: Holiday) {
    if (!confirm(`Remove ${h.name} (${h.date})?`)) return;
    try { await this.api.removeHoliday(h.date); await this.load(); } catch (e) { this.error.set(errorMessage(e)); }
  }

  private async load() {
    this.error.set('');
    const grid = this.days(); // the visible range, including the days of the previous/next month
    try {
      const data = await this.api.leaveCalendar(grid[0].date, grid[grid.length - 1].date);
      // Names only for the people on leave in this range that we don't know yet (not the whole company).
      const known = new Set(this.employees().map(e => e.id));
      const missing = data.leaves.map(l => l.employeeId).filter(id => !known.has(id));
      if (missing.length) {
        const found = await this.api.lookupEmployees(missing);
        this.employees.update(list => [...list, ...found]);
      }
      this.data.set(data);
      if (this.auth.isAdmin()) this.holidays.set(await this.api.holidays(this.year()));
    } catch (e) { this.error.set(errorMessage(e)); }
  }
}

function startOfMonth(d: Date) { return new Date(d.getFullYear(), d.getMonth(), 1); }
function addDays(d: Date, n: number) { return new Date(d.getFullYear(), d.getMonth(), d.getDate() + n); }
function iso(d: Date) { return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`; }
