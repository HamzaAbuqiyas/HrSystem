import { Component, OnDestroy, effect, inject, input, model, signal } from '@angular/core';
import { ApiService } from '../../core/api.service';

interface Option { id: string; name: string; detail: string; }

// Pick ONE employee by typing a name: asks the server for 8 matches at a time (GET /api/employees/page?search=).
// Replaces a <select> with the whole company in it (5,000 options, all downloaded first).
// Two-way binding: <app-employee-picker [(value)]="form.managerId" [exclude]="me" />
@Component({
  selector: 'app-employee-picker',
  templateUrl: './employee-picker.html',
  styleUrl: './employee-picker.css',
})
export class EmployeePickerComponent implements OnDestroy {
  private readonly api = inject(ApiService);

  readonly value = model<string | null>(null);   // the chosen employee's id (null = nobody)
  readonly exclude = input<string | null>(null);  // e.g. the employee being edited can't be their own manager
  readonly placeholder = input('Type a name…');

  readonly selectedName = signal('');
  readonly results = signal<Option[]>([]);
  readonly searching = signal(false);
  private nameFor: string | null = null; // which id selectedName belongs to
  private timer?: ReturnType<typeof setTimeout>;

  constructor() {
    // Editing an existing employee: we only have the id, so ask for that ONE name.
    effect(() => {
      const id = this.value();
      if (!id) { this.selectedName.set(''); this.nameFor = null; return; }
      if (this.nameFor === id) return; // we already know this name
      this.nameFor = id;
      this.selectedName.set('');
      this.api.lookupEmployees([id]).then(found => {
        const e = found[0];
        if (this.value() === id) this.selectedName.set(e ? `${e.firstName} ${e.lastName}` : '(unknown)');
      }).catch(() => this.selectedName.set('(unknown)'));
    });
  }

  onType(text: string) {
    clearTimeout(this.timer);
    const search = text.trim();
    if (search.length < 2) { this.results.set([]); return; }
    // Wait until typing pauses (300 ms): one request per word, not one per key.
    this.timer = setTimeout(async () => {
      this.searching.set(true);
      try {
        const page = await this.api.employeesPage({ search, page: 1, pageSize: 8 });
        this.results.set(page.items
          .filter(e => e.id !== this.exclude())
          .map(e => ({ id: e.id, name: `${e.firstName} ${e.lastName}`, detail: [e.jobTitle, e.departmentName].filter(Boolean).join(' · ') })));
      } catch {
        this.results.set([]);
      } finally {
        this.searching.set(false);
      }
    }, 300);
  }

  choose(option: Option, input: HTMLInputElement) {
    this.nameFor = option.id;
    this.selectedName.set(option.name);
    this.value.set(option.id);
    this.results.set([]);
    input.value = '';
  }

  clear() {
    this.selectedName.set('');
    this.value.set(null);
  }

  ngOnDestroy() { clearTimeout(this.timer); }
}
