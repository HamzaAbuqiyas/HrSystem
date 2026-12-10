import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ApiService, errorMessage } from '../core/api.service';
import { AuthService } from '../core/auth.service';
import { Department, Employee } from '../core/models';

@Component({
  selector: 'app-employees',
  imports: [FormsModule],
  template: `
    <h2>Employees</h2>

    @if (auth.isAdmin()) {
      <div class="grid">
        <form class="card" (ngSubmit)="addEmployee()">
          <h3>Hire an employee</h3>
          <div class="row">
            <label>First name <input name="firstName" [(ngModel)]="form.firstName" required /></label>
            <label>Last name <input name="lastName" [(ngModel)]="form.lastName" required /></label>
          </div>
          <label>Email <input name="email" type="email" [(ngModel)]="form.email" required /></label>
          <div class="row">
            <label>Hire date <input name="hireDate" type="date" [(ngModel)]="form.hireDate" required /></label>
            <label>Department
              <select name="departmentId" [(ngModel)]="form.departmentId" required>
                @for (d of departments(); track d.id) { <option [value]="d.id">{{ d.name }}</option> }
              </select>
            </label>
          </div>
          <label>Manager
            <select name="managerId" [(ngModel)]="form.managerId">
              <option [ngValue]="null">— none —</option>
              @for (e of employees(); track e.id) { <option [ngValue]="e.id">{{ e.firstName }} {{ e.lastName }}</option> }
            </select>
          </label>
          <button type="submit">Hire</button>
        </form>

        <form class="card" (ngSubmit)="addDepartment()">
          <h3>New department</h3>
          <label>Name <input name="departmentName" [(ngModel)]="departmentName" required /></label>
          <button type="submit">Create</button>
        </form>
      </div>
    }

    @if (message()) { <p class="success">{{ message() }}</p> }
    @if (error()) { <p class="error">{{ error() }}</p> }

    <table>
      <thead>
        <tr><th>Name</th><th>Email</th><th>Department</th><th>Manager</th><th>Hired</th>@if (auth.isAdmin()) {<th></th>}</tr>
      </thead>
      <tbody>
        @for (e of employees(); track e.id) {
          <tr>
            <td>{{ e.firstName }} {{ e.lastName }}</td>
            <td>{{ e.email }}</td>
            <td>{{ e.departmentName }}</td>
            <td>{{ e.managerName ?? '—' }}</td>
            <td>{{ e.hireDate }}</td>
            @if (auth.isAdmin()) { <td><button class="danger small" (click)="deactivate(e)">Deactivate</button></td> }
          </tr>
        } @empty {
          <tr><td colspan="6" class="muted">No employees yet.</td></tr>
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
  readonly error = signal('');
  readonly message = signal('');

  departmentName = '';
  form = this.emptyForm();

  async ngOnInit() { await this.load(); }

  async addEmployee() {
    await this.run(async () => {
      const created = await this.api.createEmployee(this.form);
      this.message.set(`${created.firstName} ${created.lastName} was hired.`);
      this.form = this.emptyForm();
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

  private emptyForm() {
    return { firstName: '', lastName: '', email: '', hireDate: new Date().toISOString().slice(0, 10), departmentId: '', managerId: null as string | null };
  }
}
