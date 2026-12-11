import { Component, OnInit, inject, signal } from '@angular/core';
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

  readonly employees = signal<Employee[]>([]);     // the CURRENT PAGE only
  readonly managers = signal<Employee[]>([]);      // everybody, for the hire form's manager picker (admins only)
  readonly total = signal(0);
  readonly page = signal(1);
  readonly pageSize = 25;
  private searchTimer?: ReturnType<typeof setTimeout>;
  readonly departments = signal<Department[]>([]);
  readonly newEmployee = signal<EmployeeForm>(emptyEmployeeForm());
  readonly error = signal('');
  readonly message = signal('');
  readonly searchText = signal('');
  readonly departmentId = signal('');

  search = '';
  departmentFilter = '';
  departmentName = '';

  get pages() { return Math.max(1, Math.ceil(this.total() / this.pageSize)); }

  async ngOnInit() {
    try {
      this.departments.set(await this.api.departments());
      if (this.auth.isAdmin()) this.managers.set(await this.api.employees()); // only the hire form needs everybody
    } catch (e) { this.error.set(errorMessage(e)); }
    await this.load();
  }

  // Typing: wait until the user pauses (300 ms), THEN ask the server. Not one request per key press.
  onSearch(text: string) {
    this.searchText.set(text);
    clearTimeout(this.searchTimer);
    this.searchTimer = setTimeout(() => { this.page.set(1); this.load(); }, 300);
  }

  onDepartment(id: string) { this.departmentId.set(id); this.page.set(1); this.load(); }

  goTo(page: number) { this.page.set(Math.min(Math.max(1, page), this.pages)); this.load(); }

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

  // Search, filter and paging happen in the DATABASE: only 25 rows travel, whatever the company size.
  private async load() {
    try {
      const result = await this.api.employeesPage({ search: this.searchText().trim(), departmentId: this.departmentId(), page: this.page(), pageSize: this.pageSize });
      this.employees.set(result.items);
      this.total.set(result.total);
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
