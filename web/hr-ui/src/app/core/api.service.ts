import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { AttendanceRecord, Department, Employee, EmployeeForm, Holiday, Leave, LeaveBalance, LeaveCalendar, LeaveType, EmployeeStats, LeaveStats, OrgChartNode, PayrollRunDetails, PayrollRunSummary, Payslip, Review, EmployeeDocument, DocumentCategory } from './models';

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
  payrollRuns() {
    return firstValueFrom(this.http.get<PayrollRunSummary[]>("/api/payroll/runs"));
  }
  payrollRun(id: string) {
    return firstValueFrom(this.http.get<PayrollRunDetails>(`/api/payroll/runs/${id}`));
  }
  runPayroll(year: number, month: number) {
    return firstValueFrom(this.http.post<PayrollRunSummary>("/api/payroll/runs", { year, month }));
  }
  employeeStats() {
    return firstValueFrom(this.http.get<EmployeeStats>("/api/employees/stats"));
  }
  leaveStats(year: number) {
    return firstValueFrom(this.http.get<LeaveStats>(`/api/leaves/stats?year=${year}`));
  }
  myReviews() { return firstValueFrom(this.http.get<Review[]>("/api/reviews/mine")); }
  teamReviews() { return firstValueFrom(this.http.get<Review[]>("/api/reviews/team")); }
  startReview(employeeId: string, year: number, quarter: number) {
    return firstValueFrom(this.http.post<Review>("/api/reviews", { employeeId, year, quarter }));
  }
  writeReview(id: string, body: { rating: number | null; strengths: string; improvements: string; goals: string }) {
    return firstValueFrom(this.http.put<void>(`/api/reviews/${id}`, body));
  }
  submitReview(id: string) { return firstValueFrom(this.http.post<void>(`/api/reviews/${id}/submit`, {})); }
  acknowledgeReview(id: string, comment: string) {
    return firstValueFrom(this.http.post<void>(`/api/reviews/${id}/acknowledge`, { comment }));
  }
  documents(employeeId: string) {
    return firstValueFrom(this.http.get<EmployeeDocument[]>(`/api/employees/${employeeId}/documents`));
  }
  uploadDocument(employeeId: string, file: File, category: DocumentCategory) {
    const form = new FormData(); // multipart/form-data: the browser sets the Content-Type + boundary itself
    form.append("file", file);
    form.append("category", category);
    return firstValueFrom(this.http.post<EmployeeDocument>(`/api/employees/${employeeId}/documents`, form));
  }
  deleteDocument(d: EmployeeDocument) {
    return firstValueFrom(this.http.delete<void>(`/api/employees/${d.employeeId}/documents/${d.id}`));
  }
  async downloadDocument(d: EmployeeDocument) {
    const blob = await firstValueFrom(this.http.get(`/api/employees/${d.employeeId}/documents/${d.id}`, { responseType: "blob" }));
    const url = URL.createObjectURL(blob);
    const a = document.createElement("a");
    a.href = url;
    a.download = d.fileName;
    a.click();
    URL.revokeObjectURL(url);
  }
  myPayslips() {
    return firstValueFrom(this.http.get<Payslip[]>("/api/payroll/payslips/me"));
  }
  // A file needs the JWT too, so we download it with HttpClient (the interceptor adds the token), not with a plain link.
  async downloadPayslip(p: Payslip) {
    const blob = await firstValueFrom(this.http.get(`/api/payroll/payslips/${p.id}/pdf`, { responseType: "blob" }));
    const url = URL.createObjectURL(blob);
    const a = document.createElement("a");
    a.href = url;
    a.download = `payslip-${p.year}-${String(p.month).padStart(2, "0")}-${p.employeeName.replace(/ /g, "-")}.pdf`;
    a.click();
    URL.revokeObjectURL(url);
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
