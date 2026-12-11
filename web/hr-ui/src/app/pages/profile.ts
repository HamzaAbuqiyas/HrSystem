import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, inject, input, effect, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ApiService, errorMessage } from '../core/api.service';
import { AuthService } from '../core/auth.service';
import { Department, Employee, EmployeeForm } from '../core/models';
import { DocumentsComponent } from './documents';
import { EmployeeFormComponent, toEmployeeForm } from './employee-form';

@Component({
  selector: 'app-profile',
  imports: [RouterLink, CurrencyPipe, DatePipe, EmployeeFormComponent, DocumentsComponent],
  template: `
    <a routerLink="/employees" class="link">← Employees</a>
    @if (employee(); as e) {
      <div class="profile-head">
        <div class="avatar">{{ e.firstName[0] }}{{ e.lastName[0] }}</div>
        <div>
          <h2>{{ e.firstName }} {{ e.lastName }} @if (!e.isActive) { <span class="badge rejected">Inactive</span> }</h2>
          <p class="muted">{{ e.jobTitle }} · {{ e.departmentName }}</p>
        </div>
      </div>

      <div class="grid">
        <section class="card">
          <h3>Contact</h3>
          <p>📧 {{ e.email }}</p>
          <p>📞 {{ e.phoneNumber ?? '—' }}</p>
          <p>🎂 {{ e.dateOfBirth ? (e.dateOfBirth | date: 'longDate') : '—' }}</p>
        </section>
        <section class="card">
          <h3>Job</h3>
          <p>Hired on <b>{{ e.hireDate | date: 'longDate' }}</b> ({{ years(e.hireDate) }})</p>
          <p>Manager: @if (e.managerId) { <a [routerLink]="['/employees', e.managerId]">{{ e.managerName }}</a> } @else { — }</p>
          @if (e.monthlySalary !== null) {
            <p>Monthly salary: <b>{{ e.monthlySalary | currency: 'USD' }}</b>&nbsp;<span class="muted">(private)</span></p>
          }
        </section>
      </div>

      @if (auth.isAdmin() || auth.user()?.employeeId === e.id) {
        <app-documents [employeeId]="e.id" />
      }

      @if (auth.isAdmin() && form(); as f) {
        <section class="card">
          <h3>Edit</h3>
          <app-employee-form [value]="f" [departments]="departments()" [managers]="others()"
                             submitLabel="Save changes" (save)="saveChanges($event)" />
        </section>
      }
    }
    @if (message()) { <p class="success">{{ message() }}</p> }
    @if (error()) { <p class="error">{{ error() }}</p> }
  `,
})
export class ProfilePage {
  protected readonly auth = inject(AuthService);
  private readonly api = inject(ApiService);

  readonly id = input.required<string>(); // from the URL /employees/:id (withComponentInputBinding)

  readonly employee = signal<Employee | null>(null);
  readonly form = signal<EmployeeForm | null>(null);
  readonly departments = signal<Department[]>([]);
  readonly others = signal<Employee[]>([]);
  readonly error = signal('');
  readonly message = signal('');

  constructor() {
    effect(() => { this.load(this.id()); }); // reload when the id in the URL changes
  }

  years(hireDate: string): string {
    const years = (Date.now() - new Date(hireDate).getTime()) / (365.25 * 24 * 3600 * 1000);
    return years < 1 ? 'less than a year' : `${Math.floor(years)} year${years >= 2 ? 's' : ''}`;
  }

  async saveChanges(form: EmployeeForm) {
    this.error.set('');
    this.message.set('');
    try {
      await this.api.updateEmployee(this.id(), form);
      this.message.set('Saved.');
      await this.load(this.id());
    } catch (e) {
      this.error.set(errorMessage(e));
    }
  }

  private async load(id: string) {
    this.error.set('');
    try {
      const employee = await this.api.employee(id);
      this.employee.set(employee);
      this.form.set(toEmployeeForm(employee));
      if (this.auth.isAdmin()) {
        this.departments.set(await this.api.departments());
        this.others.set((await this.api.employees()).filter(e => e.id !== id));
      }
    } catch (e) {
      this.error.set(errorMessage(e));
    }
  }
}
