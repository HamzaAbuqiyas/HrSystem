import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { AttendanceRecord, Department, Employee, EmployeeForm, Holiday, Leave, LeaveBalance, LeaveCalendar, LeaveType, OrgChartNode } from './models';

// One place for all calls. Every URL goes to the GATEWAY (/api/...), never to a service directly.
@Injectable({ providedIn: 'root' })
export class ApiService {
  private readonly http = inject(HttpClient);

  // Employees service
  employees(includeInactive = false) {
    return firstValueFrom(this.http.get<Employee[]>(`/api/employees?includeInactive=${includeInactive}`));
  }
  employee(id: string) {
    return firstValueFrom(this.http.get<Employee>(`/api/employees/${id}`));
  }
  createEmployee(body: EmployeeForm) {
    return firstValueFrom(this.http.post<Employee>("/api/employees", body));
  }
  updateEmployee(id: string, body: EmployeeForm) {
    return firstValueFrom(this.http.put<void>(`/api/employees/${id}`, body));
  }
  orgChart() {
    return firstValueFrom(this.http.get<OrgChartNode[]>("/api/employees/org-chart"));
  }
  deactivateEmployee(id: string) {
    return firstValueFrom(this.http.delete<void>(`/api/employees/${id}`));
  }
  departments() {
    return firstValueFrom(this.http.get<Department[]>('/api/departments'));
  }
  createDepartment(name: string) {
    return firstValueFrom(this.http.post<Department>('/api/departments', { name }));
  }

  // Leave service
  leaves(employeeId: string) {
    return firstValueFrom(this.http.get<Leave[]>(`/api/leaves?employeeId=${employeeId}`));
  }
  requestLeave(body: { employeeId: string; type: LeaveType; reason: string; startDate: string; endDate: string }) {
    return firstValueFrom(this.http.post<Leave>('/api/leaves', body));
  }
  approveLeave(id: string) { return firstValueFrom(this.http.post<void>(`/api/leaves/${id}/approve`, {})); }
  rejectLeave(id: string) { return firstValueFrom(this.http.post<void>(`/api/leaves/${id}/reject`, {})); }
  cancelLeave(id: string) { return firstValueFrom(this.http.post<void>(`/api/leaves/${id}/cancel`, {})); }
  leaveBalance(employeeId: string, year: number) {
    return firstValueFrom(this.http.get<LeaveBalance[]>(`/api/leaves/balance?employeeId=${employeeId}&year=${year}`));
  }
  leaveCalendar(from: string, to: string) {
    return firstValueFrom(this.http.get<LeaveCalendar>(`/api/leaves/calendar?from=${from}&to=${to}`));
  }
  holidays(year: number) {
    return firstValueFrom(this.http.get<Holiday[]>(`/api/leaves/holidays?year=${year}`));
  }
  addHoliday(date: string, name: string) {
    return firstValueFrom(this.http.post<Holiday>("/api/leaves/holidays", { date, name }));
  }
  removeHoliday(date: string) {
    return firstValueFrom(this.http.delete<void>(`/api/leaves/holidays/${date}`));
  }

  // Attendance service
  checkIn(employeeId: string) {
    return firstValueFrom(this.http.post<AttendanceRecord>('/api/attendance/check-in', { employeeId }));
  }
  checkOut(employeeId: string) {
    return firstValueFrom(this.http.post<AttendanceRecord>('/api/attendance/check-out', { employeeId }));
  }
  myToday(employeeId: string) {
    return firstValueFrom(this.http.get<AttendanceRecord>(`/api/attendance/employees/${employeeId}/today`));
  }
  today() {
    return firstValueFrom(this.http.get<AttendanceRecord[]>('/api/attendance/today'));
  }
}

// Turns an API error (ProblemDetails, validation errors or a plain string) into one readable line.
export function errorMessage(error: unknown): string {
  if (error instanceof HttpErrorResponse) {
    const body = error.error;
    if (typeof body === 'string' && body) return body;
    if (body?.errors) return Object.values(body.errors as Record<string, string[]>).flat().join(' ');
    if (body?.detail) return body.detail;
    if (body?.title) return body.title;
    if (error.status === 403) return 'You are not allowed to do this.';
    if (error.status === 429) return 'Too many requests, wait a few seconds.';
    return `Request failed (${error.status}).`;
  }
  return 'Something went wrong.';
}
