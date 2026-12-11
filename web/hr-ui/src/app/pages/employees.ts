import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ApiService, errorMessage } from '../core/api.service';
import { AuthService } from '../core/auth.service';
import { Department, Employee, EmployeeForm } from '../core/models';
import { EmployeeFormComponent, emptyEmployeeForm } from './employee-form';

@Component({
  selector: 'app-employees',
  imports: [FormsModule, RouterLink, EmployeeFormComponent],
  template: `
    <div class="title-row">
      <h2>Employees</h2>
      <a routerLink="/org-chart" class="link">🌳 Org chart</a>
    </div>

    @if (auth.isAdmin()) {
      <div class="grid wide-first">
        <section class="card">
          <h3>Hire an employee</h3>
          <app-employee-form [value]="newEmployee()" [departments]="departments()" [managers]="employees()"
                             submitLabel="Hire" (save)="addEmployee($event)" />
        </section>
        <form class="card" (ngSubmit)="addDepartment()">
          <h3>New department</h3>
          <label>Name <input name="departmentName" [(ngModel)]="departmentName" required /></label>
          <button type="submit">Create</button>
        </form>
      </div>
    }

    @if (message()) { <p class="success">{{ message() }}</p> }
    @if (error()) { <p class="error">{{ error() }}</p> }

    <div class="toolbar">
      <input placeholder="🔍 Search name, email or job title" [(ngModel)]="search" name="search" (ngModelChange)="searchText.set($event)" />
      <select [(ngModel)]="departmentFilter" name="dep" (ngModelChange)="departmentId.set($event)">
        <option value="">All departments</option>
        @for (d of departments(); track d.id) { <option [value]="d.id">{{ d.name }}</option> }
      </select>
      <span class="muted">{{ filtered().length }} people</span>
    </div>

    <table>
      <thead>
        <tr><th>Name</th><th>Job title</th><th>Department</th><th>Manager</th><th>Email</th><th>Hired</th>@if (auth.isAdmin()) {<th></th>}</tr>
      </thead>
      <tbody>
        @for (e of filtered(); track e.id) {
          <tr>
            <td><a class="person" [routerLink]="['/employees', e.id]"><span class="avatar sm">{{ e.firstName[0] }}{{ e.lastName[0] }}</span>{{ e.firstName }} {{ e.lastName }}</a></td>
            <td>{{ e.jobTitle }}</td>
            <td>{{ e.departmentName }}</td>
            <td>{{ e.managerName ?? '—' }}</td>
            <td>{{ e.email }}</td>
            <td>{{ e.hireDate }}</td>
            @if (auth.isAdmin()) { <td><button class="danger small" (click)="deactivate(e)">Deactivate</button></td> }
          </tr>
        } @empty {
          <tr><td colspan="7" class="muted">No employees found.</td></tr>
        }
      </tbody>
    </table>
  `,
})
export class EmployeesPage implements OnInit {
  protected readonly auth = inject(AuthService);
  private readonly api = inject(ApiService);

  readonly employees = signal<Employee[]>([]);
  readonly departments = signal<Department[]>([]);
  readonly newEmployee = signal<EmployeeForm>(emptyEmployeeForm());
  readonly error = signal('');
  readonly message = signal('');
  readonly searchText = signal('');
  readonly departmentId = signal('');

  search = '';
  departmentFilter = '';
  departmentName = '';

  // Recomputed automatically when the list, the search or the department changes.
  readonly filtered = computed(() => {
    const text = this.searchText().trim().toLowerCase();
    return this.employees().filter(e =>
      (!this.departmentId() || e.departmentId === this.departmentId()) &&
      (!text || `${e.firstName} ${e.lastName} ${e.email} ${e.jobTitle}`.toLowerCase().includes(text)));
  });

  async ngOnInit() { await this.load(); }

  async addEmployee(form: EmployeeForm) {
    await this.run(async () => {
      const created = await this.api.createEmployee(form);
      this.message.set(`${created.firstName} ${created.lastName} was hired as ${created.jobTitle}.`);
      this.newEmployee.set(emptyEmployeeForm());
    });
  }

  async addDepartment() {
    await this.run(async () => {
      const created = await this.api.createDepartment(this.departmentName);
      this.message.set(`Department ${created.name} created.`);
      this.departmentName = '';
    });
  }

  async deactivate(employee: Employee) {
    if (!confirm(`Deactivate ${employee.firstName} ${employee.lastName}?`)) return;
    await this.run(async () => {
      await this.api.deactivateEmployee(employee.id);
      this.message.set(`${employee.firstName} ${employee.lastName} was deactivated.`);
    });
  }

  private async load() {
    try {
      this.employees.set(await this.api.employees());
      this.departments.set(await this.api.departments());
    } catch (e) {
      this.error.set(errorMessage(e));
    }
  }

  private async run(action: () => Promise<void>) {
    this.error.set('');
    this.message.set('');
    try {
      await action();
      await this.load();
    } catch (e) {
      this.error.set(errorMessage(e));
    }
  }
}
