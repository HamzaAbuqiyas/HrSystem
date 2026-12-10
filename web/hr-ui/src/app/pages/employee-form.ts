import { Component, effect, input, output } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Department, Employee, EmployeeForm } from '../core/models';

// One form for "hire" and "edit" (same fields, same rules).
@Component({
  selector: 'app-employee-form',
  imports: [FormsModule],
  template: `
    <form (ngSubmit)="save.emit(form)" class="form">
      <div class="row">
        <label>First name <input name="firstName" [(ngModel)]="form.firstName" required /></label>
        <label>Last name <input name="lastName" [(ngModel)]="form.lastName" required /></label>
      </div>
      <div class="row">
        <label>Email <input name="email" type="email" [(ngModel)]="form.email" required /></label>
        <label>Phone <input name="phone" [(ngModel)]="form.phoneNumber" /></label>
      </div>
      <div class="row">
        <label>Job title <input name="jobTitle" [(ngModel)]="form.jobTitle" required /></label>
        <label>Monthly salary <input name="salary" type="number" min="0" step="0.01" [(ngModel)]="form.monthlySalary" required /></label>
      </div>
      <div class="row">
        <label>Hire date <input name="hireDate" type="date" [(ngModel)]="form.hireDate" required /></label>
        <label>Date of birth <input name="dob" type="date" [(ngModel)]="form.dateOfBirth" /></label>
      </div>
      <div class="row">
        <label>Department
          <select name="departmentId" [(ngModel)]="form.departmentId" required>
            @for (d of departments(); track d.id) { <option [value]="d.id">{{ d.name }}</option> }
          </select>
        </label>
        <label>Manager
          <select name="managerId" [(ngModel)]="form.managerId">
            <option [ngValue]="null">— none —</option>
            @for (e of managers(); track e.id) { <option [ngValue]="e.id">{{ e.firstName }} {{ e.lastName }}</option> }
          </select>
        </label>
      </div>
      <button type="submit">{{ submitLabel() }}</button>
    </form>
  `,
})
export class EmployeeFormComponent {
  readonly value = input<EmployeeForm>(emptyEmployeeForm());
  readonly departments = input<Department[]>([]);
  readonly managers = input<Employee[]>([]);
  readonly submitLabel = input('Save');
  readonly save = output<EmployeeForm>();

  form: EmployeeForm = emptyEmployeeForm();

  constructor() {
    // Copy the input, so typing doesn't change the parent's object until "save".
    effect(() => { this.form = { ...this.value() }; });
  }
}

export function emptyEmployeeForm(): EmployeeForm {
  return {
    firstName: '', lastName: '', email: '', hireDate: new Date().toISOString().slice(0, 10),
    departmentId: '', managerId: null, jobTitle: '', monthlySalary: 0, phoneNumber: null, dateOfBirth: null,
  };
}

export function toEmployeeForm(e: Employee): EmployeeForm {
  return {
    firstName: e.firstName, lastName: e.lastName, email: e.email, hireDate: e.hireDate, departmentId: e.departmentId,
    managerId: e.managerId, jobTitle: e.jobTitle, monthlySalary: e.monthlySalary ?? 0, phoneNumber: e.phoneNumber,
    dateOfBirth: e.dateOfBirth,
  };
}
