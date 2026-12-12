import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { AttendanceRecord, PagedResult, Celebrations, EmployeeName, Department, Employee, EmployeeForm, Holiday, Leave, LeaveBalance, LeaveCalendar, LeaveType, LeaveTypeInfo, LookupItem, Setting, EmployeeStats, LeaveStats, OrgChartNode, PayrollRunDetails, PayrollRunSummary, Payslip, Review, EmployeeDocument, DocumentCategory, PublicJob, JobSummary, NewJob, Candidate, CandidateStage, ExpenseClaim, ExpenseCategory, ExpenseStatus, Asset, AssetType, AssetStatus, AssetAssignment, AuditPage, AppNotification, Checklist, TemplateTask, Goal, Course, Enrollment, Announcement, AnnouncementCategory, Survey, SurveyResults } from "./models";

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
  // One level: the top (no managerId) or the direct reports of one manager.
  orgChart(managerId?: string) {
    return firstValueFrom(this.http.get<OrgChartNode[]>(`/api/employees/org-chart${managerId ? '?managerId=' + managerId : ''}`));
  }
  // A manager's direct reports, filtered by the Employees database (never the whole company).
  team(managerId: string) {
    return firstValueFrom(this.http.get<Employee[]>(`/api/employees?managerId=${managerId}`));
  }
  // People shown on the manager pages: admins everybody (pickers), managers only their team.
  peopleIManage(isAdmin: boolean, me: string | null | undefined) {
    return isAdmin ? this.employees() : me ? this.team(me) : Promise.resolve([] as Employee[]);
  }
  // One page of the employee list + the total (server-side search and paging).
  employeesPage(query: { search?: string; departmentId?: string; page: number; pageSize: number }) {
    const params: Record<string, string> = { page: String(query.page), pageSize: String(query.pageSize) };
    if (query.search) params['search'] = query.search;
    if (query.departmentId) params['departmentId'] = query.departmentId;
    return firstValueFrom(this.http.get<PagedResult<Employee>>('/api/employees/page', { params }));
  }
  celebrations() {
    return firstValueFrom(this.http.get<Celebrations>('/api/employees/celebrations'));
  }
  // Names for just these people (max 500 per call).
  async lookupEmployees(ids: string[]): Promise<EmployeeName[]> {
    const unique = [...new Set(ids)];
    if (unique.length === 0) return [];
    const chunks: string[][] = [];
    for (let i = 0; i < unique.length; i += 500) chunks.push(unique.slice(i, i + 500));
    const results = await Promise.all(chunks.map(c => firstValueFrom(this.http.post<EmployeeName[]>('/api/employees/lookup', { ids: c }))));
    return results.flat();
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
  // What I may decide (admins: all, managers: their team), in ONE call.
  pendingLeaves() { return firstValueFrom(this.http.get<Leave[]>('/api/leaves/pending')); }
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
  leaveTypes(all = false) {
    return firstValueFrom(this.http.get<LeaveTypeInfo[]>(`/api/leaves/types${all ? '?all=true' : ''}`));
  }
  createLeaveType(body: LeaveTypeInfo) { return firstValueFrom(this.http.post<LeaveTypeInfo>('/api/leaves/types', body)); }
  updateLeaveType(name: string, body: LeaveTypeInfo) {
    return firstValueFrom(this.http.put<LeaveTypeInfo>(`/api/leaves/types/${encodeURIComponent(name)}`, body));
  }
  workWeek() { return firstValueFrom(this.http.get<{ weekendDays: string[] }>('/api/leaves/work-week')); }
  setWorkWeek(weekendDays: string[]) { return firstValueFrom(this.http.put<void>('/api/leaves/work-week', { weekendDays })); }
  // ----- Reference data (same endpoints in every service: {service}/lookups/{kind}, {service}/settings)
  lookups(service: string, kind: string, all = false) {
    return firstValueFrom(this.http.get<LookupItem[]>(`/api/${service}/lookups/${kind}${all ? '?all=true' : ''}`));
  }
  addLookup(service: string, kind: string, name: string) {
    return firstValueFrom(this.http.post<LookupItem>(`/api/${service}/lookups/${kind}`, { name }));
  }
  updateLookup(service: string, item: LookupItem) {
    return firstValueFrom(this.http.put<LookupItem>(`/api/${service}/lookups/${item.kind}/${item.id}`, { isActive: item.isActive, sortOrder: item.sortOrder }));
  }
  settings(service: string) { return firstValueFrom(this.http.get<Setting[]>(`/api/${service}/settings`)); }
  updateSetting(service: string, key: string, value: string) {
    return firstValueFrom(this.http.put<Setting>(`/api/${service}/settings/${key}`, { value }));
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
  // How many people checked in today: one number (the list is 1 MB for 5,000 people).
  todayCount() {
    return firstValueFrom(this.http.get<{ count: number }>('/api/attendance/today/count'));
  }
  today() {
    return firstValueFrom(this.http.get<AttendanceRecord[]>('/api/attendance/today'));
  }

  // Recruitment service
  publicJobs() { return firstValueFrom(this.http.get<PublicJob[]>('/api/recruitment/jobs/public')); }
  apply(jobId: string, body: { fullName: string; email: string; phone: string | null; coverLetter: string | null }) {
    return firstValueFrom(this.http.post<{ id: string }>(`/api/recruitment/jobs/${jobId}/apply`, body));
  }
  jobs() { return firstValueFrom(this.http.get<JobSummary[]>('/api/recruitment/jobs')); }
  createJob(body: NewJob) { return firstValueFrom(this.http.post<{ id: string }>('/api/recruitment/jobs', body)); }
  closeJob(id: string) { return firstValueFrom(this.http.post<void>(`/api/recruitment/jobs/${id}/close`, {})); }
  candidates(jobId: string) { return firstValueFrom(this.http.get<Candidate[]>(`/api/recruitment/jobs/${jobId}/candidates`)); }
  moveCandidate(id: string, stage: CandidateStage, rating: number | null, notes: string | null) {
    return firstValueFrom(this.http.post<void>(`/api/recruitment/candidates/${id}/stage`, { stage, rating, notes }));
  }
  hireCandidate(id: string, hireDate: string, monthlySalary: number, managerId: string | null) {
    return firstValueFrom(this.http.post<{ employeeId: string }>(`/api/recruitment/candidates/${id}/hire`, { hireDate, monthlySalary, managerId }));
  }

  // Expenses service
  myExpenses() { return firstValueFrom(this.http.get<ExpenseClaim[]>('/api/expenses/mine')); }
  allExpenses(status?: ExpenseStatus) { return firstValueFrom(this.http.get<ExpenseClaim[]>('/api/expenses/' + (status ? `?status=${status}` : ''))); }
  submitExpense(body: { category: ExpenseCategory; amount: number; expenseDate: string; description: string }) {
    return firstValueFrom(this.http.post<ExpenseClaim>('/api/expenses/', body));
  }
  approveExpense(id: string) { return firstValueFrom(this.http.post<void>(`/api/expenses/${id}/approve`, {})); }
  rejectExpense(id: string, reason: string | null) { return firstValueFrom(this.http.post<void>(`/api/expenses/${id}/reject`, { reason })); }

  // Assets service
  myAssets() { return firstValueFrom(this.http.get<Asset[]>('/api/assets/mine')); }
  assets() { return firstValueFrom(this.http.get<Asset[]>('/api/assets/')); }
  createAsset(body: { type: AssetType; model: string; serialNumber: string; purchaseDate: string | null; purchaseCost: number | null }) {
    return firstValueFrom(this.http.post<Asset>('/api/assets/', body));
  }
  assignAsset(id: string, employeeId: string, employeeName: string) {
    return firstValueFrom(this.http.post<void>(`/api/assets/${id}/assign`, { employeeId, employeeName }));
  }
  returnAsset(id: string, note: string | null) { return firstValueFrom(this.http.post<void>(`/api/assets/${id}/return`, { note })); }
  setAssetStatus(id: string, status: AssetStatus) { return firstValueFrom(this.http.post<void>(`/api/assets/${id}/status`, { status })); }
  assetHistory(id: string) { return firstValueFrom(this.http.get<AssetAssignment[]>(`/api/assets/${id}/history`)); }

  // Audit service
  audit(page: number, source: string) {
    return firstValueFrom(this.http.get<AuditPage>(`/api/audit/?page=${page}` + (source ? `&source=${source}` : '')));
  }
  notifications() { return firstValueFrom(this.http.get<AppNotification[]>('/api/audit/notifications')); }

  // Onboarding service
  checklists(includeCompleted = false) { return firstValueFrom(this.http.get<Checklist[]>(`/api/onboarding/checklists?includeCompleted=${includeCompleted}`)); }
  myChecklists() { return firstValueFrom(this.http.get<Checklist[]>('/api/onboarding/mine')); }
  toggleTask(id: string) { return firstValueFrom(this.http.post<Checklist>(`/api/onboarding/tasks/${id}/toggle`, {})); }
  templates() { return firstValueFrom(this.http.get<TemplateTask[]>('/api/onboarding/templates/')); }
  addTemplate(body: Omit<TemplateTask, 'id'>) { return firstValueFrom(this.http.post<TemplateTask>('/api/onboarding/templates/', body)); }
  deleteTemplate(id: string) { return firstValueFrom(this.http.delete<void>(`/api/onboarding/templates/${id}`)); }

  // Development service
  goals(employeeId: string | null, year: number, quarter: number) {
    return firstValueFrom(this.http.get<Goal[]>(`/api/development/goals/?year=${year}&quarter=${quarter}` + (employeeId ? `&employeeId=${employeeId}` : '')));
  }
  createGoal(body: { employeeId: string | null; title: string; description: string | null; year: number; quarter: number; keyResults: { title: string; start: number; target: number; unit: string | null }[] }) {
    return firstValueFrom(this.http.post<Goal>('/api/development/goals/', body));
  }
  updateKeyResult(id: string, current: number) { return firstValueFrom(this.http.put<Goal>(`/api/development/goals/key-results/${id}`, { current })); }
  deleteGoal(id: string) { return firstValueFrom(this.http.delete<void>(`/api/development/goals/${id}`)); }
  courses() { return firstValueFrom(this.http.get<Course[]>('/api/development/courses')); }
  createCourse(body: Omit<Course, 'id'>) { return firstValueFrom(this.http.post<Course>('/api/development/courses', body)); }
  enroll(courseId: string) { return firstValueFrom(this.http.post<string>(`/api/development/courses/${courseId}/enroll`, {})); }
  assignCourse(courseId: string, employeeId: string, employeeName: string, dueDate: string | null) {
    return firstValueFrom(this.http.post<string>(`/api/development/courses/${courseId}/assign`, { employeeId, employeeName, dueDate }));
  }
  completeEnrollment(id: string) { return firstValueFrom(this.http.post<void>(`/api/development/enrollments/${id}/complete`, {})); }
  myTraining() { return firstValueFrom(this.http.get<Enrollment[]>('/api/development/training/mine')); }
  allEnrollments() { return firstValueFrom(this.http.get<Enrollment[]>('/api/development/training/enrollments')); }

  // Engagement service
  announcements(take = 20) { return firstValueFrom(this.http.get<Announcement[]>(`/api/engagement/announcements?take=${take}`)); }
  postAnnouncement(body: { title: string; body: string; category: AnnouncementCategory; pinned: boolean }) {
    return firstValueFrom(this.http.post<Announcement>('/api/engagement/announcements', body));
  }
  deleteAnnouncement(id: string) { return firstValueFrom(this.http.delete<void>(`/api/engagement/announcements/${id}`)); }
  surveys() { return firstValueFrom(this.http.get<Survey[]>('/api/engagement/surveys')); }
  createSurvey(question: string, kind: 'ENps' | 'Rating', openDays: number) { return firstValueFrom(this.http.post<{ id: string }>('/api/engagement/surveys', { question, kind, openDays })); }
  answerSurvey(id: string, score: number, comment: string | null) { return firstValueFrom(this.http.post<void>(`/api/engagement/surveys/${id}/answer`, { score, comment })); }
  closeSurvey(id: string) { return firstValueFrom(this.http.post<void>(`/api/engagement/surveys/${id}/close`, {})); }
  surveyResults(id: string) { return firstValueFrom(this.http.get<SurveyResults>(`/api/engagement/surveys/${id}/results`)); }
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
