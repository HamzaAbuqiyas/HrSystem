import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ApiService, errorMessage } from '../../../core/api.service';
import { AuthService } from '../../../core/auth.service';
import { Department, Employee, EmployeeForm } from '../../../core/models';
import { EmployeeFormComponent, emptyEmployeeForm } from '../employee-form/employee-form';
import { AlertsComponent } from '../../../shared/alerts/alerts';
import { PageHeaderComponent } from '../../../shared/page-header/page-header';

@Component({
  selector: 'app-employees',
  imports: [PageHeaderComponent, AlertsComponent, FormsModule, RouterLink, EmployeeFormComponent],
  templateUrl: './employees-list.html',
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
