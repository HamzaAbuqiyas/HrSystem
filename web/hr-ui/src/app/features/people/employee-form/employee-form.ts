import { Component, effect, input, output } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Department, Employee, EmployeeForm } from '../../../core/models';
import { EmployeePickerComponent } from '../../../shared/employee-picker/employee-picker';

// One form for "hire" and "edit" (same fields, same rules).
@Component({
  selector: 'app-employee-form',
  imports: [FormsModule, EmployeePickerComponent],
  templateUrl: './employee-form.html',
})
export class EmployeeFormComponent {
  readonly value = input<EmployeeForm>(emptyEmployeeForm());
  readonly departments = input<Department[]>([]);
  readonly employeeId = input<string | null>(null); // when editing: can't be picked as their own manager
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
