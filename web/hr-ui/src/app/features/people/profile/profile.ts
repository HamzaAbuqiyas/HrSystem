import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, inject, input, effect, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ApiService, errorMessage } from '../../../core/api.service';
import { AuthService } from '../../../core/auth.service';
import { Department, Employee, EmployeeForm } from '../../../core/models';
import { DocumentsComponent } from '../documents/documents';
import { EmployeeFormComponent, toEmployeeForm } from '../employee-form/employee-form';
import { AlertsComponent } from '../../../shared/alerts/alerts';

@Component({
  selector: 'app-profile',
  imports: [AlertsComponent, RouterLink, CurrencyPipe, DatePipe, EmployeeFormComponent, DocumentsComponent],
  templateUrl: './profile.html',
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
