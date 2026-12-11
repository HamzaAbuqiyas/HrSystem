// The shapes of the JSON our APIs return (same names as the C# DTOs, in camelCase).

export interface TokenResponse { accessToken: string; expiresAtUtc: string; refreshToken: string; refreshTokenExpiresAtUtc: string; }

export interface CurrentUser {
  sub: string;
  email: string;
  roles: string[];
  employeeId: string | null;
  exp: number; // seconds since 1970
}

export interface Department { id: string; name: string; }

export interface Employee {
  id: string;
  firstName: string;
  lastName: string;
  email: string;
  hireDate: string;
  isActive: boolean;
  departmentId: string;
  departmentName: string;
  managerId: string | null;
  managerName: string | null;
  jobTitle: string;
  phoneNumber: string | null;
  dateOfBirth: string | null;
  monthlySalary: number | null; // null when you are not allowed to see it
}

export interface EmployeeForm {
  firstName: string;
  lastName: string;
  email: string;
  hireDate: string;
  departmentId: string;
  managerId: string | null;
  jobTitle: string;
  monthlySalary: number;
  phoneNumber: string | null;
  dateOfBirth: string | null;
}

// ONE level of the org chart; the next level is loaded when the node is opened.
export interface OrgChartNode {
  id: string;
  name: string;
  jobTitle: string;
  departmentName: string;
  reportCount: number;
}

export interface PagedResult<T> { items: T[]; total: number; page: number; pageSize: number; }

export interface Celebration { employeeId: string; firstName: string; lastName: string; kind: 'Birthday' | 'Anniversary'; date: string; years: number | null; }
export interface Celebrations { items: Celebration[]; total: number; }

// Just enough to show a name (team calendar, approvals): from POST /api/employees/lookup.
export interface EmployeeName { id: string; firstName: string; lastName: string; jobTitle: string; departmentId: string; departmentName: string; }

export type LeaveType = string; // a name from the LeaveTypes table (admin-managed data)
export interface LeaveTypeInfo { name: string; daysPerYear: number; isPaid: boolean; isActive: boolean; }
export type LeaveStatus = 'Pending' | 'Approved' | 'Rejected' | 'Cancelled';

export interface Leave {
  id: string;
  employeeId: string;
  type: LeaveType;
  reason: string;
  startDate: string;
  endDate: string;
  status: LeaveStatus;
  days: number;
}

export interface AttendanceRecord {
  id: string;
  employeeId: string;
  date: string;
  checkInUtc: string;
  checkOutUtc: string | null;
  isCheckedOut: boolean;
  hoursWorked: number | null;
}

export interface LeaveBalance { leaveType: LeaveType; entitled: number; used: number; pending: number; remaining: number; }

export interface CalendarLeave { id: string; employeeId: string; type: LeaveType; startDate: string; endDate: string; status: LeaveStatus; days: number; }
export interface Holiday { date: string; name: string; }
export interface LeaveCalendar { from: string; to: string; weekendDays: string[]; holidays: Holiday[]; leaves: CalendarLeave[]; }

export interface PayrollRunSummary { id: string; year: number; month: number; workingDays: number; employees: number; totalGross: number; totalNet: number; createdAtUtc: string; createdBy: string; }
export interface Payslip {
  id: string; employeeId: string; employeeName: string; email: string; jobTitle: string; departmentName: string; year: number; month: number;
  baseSalary: number; workingDays: number; unpaidDays: number; unpaidDeduction: number; grossPay: number; socialSecurity: number; incomeTax: number; netPay: number;
}
export interface PayrollRunDetails { summary: PayrollRunSummary; payslips: Payslip[]; }

export interface DepartmentStats { department: string; headcount: number; monthlyPayroll: number; averageSalary: number; }
export interface EmployeeStats {
  activeEmployees: number; inactiveEmployees: number; departments: number; monthlyPayroll: number; averageTenureYears: number;
  byDepartment: DepartmentStats[]; hiresLast12Months: { year: number; month: number; hires: number }[];
}
export interface LeaveStats { year: number; pendingRequests: number; onLeaveToday: number; types: string[]; byMonth: { month: number; days: Record<string, number> }[]; }

export type ReviewStatus = 'Draft' | 'Submitted' | 'Acknowledged';
export interface Review {
  id: string; employeeId: string; employeeName: string; reviewerName: string; year: number; quarter: number; rating: number | null;
  strengths: string; improvements: string; goals: string; status: ReviewStatus; employeeComment: string | null;
  createdAtUtc: string; submittedAtUtc: string | null; acknowledgedAtUtc: string | null;
}

// Reference data (admin-managed lists): plain names from the database, not fixed unions.
export interface LookupItem { id: number; kind: string; name: string; isActive: boolean; sortOrder: number; }
export interface Setting { key: string; value: string; description: string; min: number | null; max: number | null; }
export type DocumentCategory = string;
export interface EmployeeDocument { id: string; employeeId: string; category: DocumentCategory; fileName: string; contentType: string; sizeBytes: number; uploadedBy: string; uploadedAtUtc: string; }

// ---------- Recruitment ----------
export type EmploymentType = string;
export type CandidateStage = 'Applied' | 'Screening' | 'Interview' | 'Offer' | 'Hired' | 'Rejected';
export const PIPELINE: CandidateStage[] = ['Applied', 'Screening', 'Interview', 'Offer', 'Hired'];
export interface PublicJob {
  id: string; title: string; departmentName: string; location: string; employmentType: EmploymentType; description: string;
  salaryMin: number | null; salaryMax: number | null; createdAtUtc: string;
}
export interface JobSummary extends PublicJob { departmentId: string; status: 'Open' | 'Closed'; pipeline: Record<CandidateStage, number>; }
export interface NewJob {
  title: string; departmentId: string; departmentName: string; location: string; employmentType: EmploymentType; description: string;
  salaryMin: number | null; salaryMax: number | null;
}
export interface Candidate {
  id: string; jobOpeningId: string; fullName: string; email: string; phone: string | null; coverLetter: string | null; stage: CandidateStage;
  rating: number | null; notes: string | null; appliedAtUtc: string; stageChangedAtUtc: string; hiredEmployeeId: string | null;
}

// ---------- Expenses ----------
export type ExpenseCategory = string;
export type ExpenseStatus = 'Submitted' | 'Approved' | 'Rejected' | 'Paid';
export interface ExpenseClaim {
  id: string; employeeId: string; employeeEmail: string; category: ExpenseCategory; amount: number; expenseDate: string; description: string;
  status: ExpenseStatus; decidedBy: string | null; decidedAtUtc: string | null; rejectionReason: string | null; paidAtUtc: string | null; createdAtUtc: string;
}

// ---------- Assets ----------
export type AssetType = string;
export type AssetStatus = 'Available' | 'Assigned' | 'InRepair' | 'Retired';
export interface Asset {
  id: string; tag: string; type: AssetType; model: string; serialNumber: string; purchaseDate: string | null; purchaseCost: number | null;
  status: AssetStatus; assignedToEmployeeId: string | null; assignedToName: string | null; assignedAtUtc: string | null;
}
export interface AssetAssignment { id: string; employeeId: string; employeeName: string; assignedAtUtc: string; returnedAtUtc: string | null; returnNote: string | null; }

// ---------- Audit ----------
export interface AuditItem { id: string; eventType: string; source: string; occurredOnUtc: string; employeeId: string | null; summary: string; payloadJson: string; }
export interface AuditPage { total: number; page: number; pageSize: number; items: AuditItem[]; }
export interface AppNotification { id: string; source: string; occurredOnUtc: string; message: string; }

// ---------- Onboarding ----------
export type TaskOwner = 'HR' | 'IT' | 'Manager' | 'Employee';
export interface ChecklistTask { id: string; title: string; owner: TaskOwner; dueDate: string; doneAtUtc: string | null; doneBy: string | null; }
export interface Checklist {
  id: string; employeeId: string; employeeName: string; kind: 'Onboarding' | 'Offboarding'; startDate: string; completedAtUtc: string | null;
  progress: number; overdue: number; tasks: ChecklistTask[];
}
export interface TemplateTask { id: string; kind: 'Onboarding' | 'Offboarding'; title: string; owner: TaskOwner; dueOffsetDays: number; }

// ---------- Development ----------
export interface KeyResult { id: string; title: string; start: number; target: number; current: number; unit: string | null; progress: number; }
export interface Goal { id: string; employeeId: string; title: string; description: string | null; year: number; quarter: number; progress: number; createdBy: string; keyResults: KeyResult[]; }
export type CourseCategory = string;
export interface Course { id: string; title: string; description: string; category: CourseCategory; provider: string; durationHours: number; mandatory: boolean; validityMonths: number | null; }
export type EnrollmentState = 'Assigned' | 'Overdue' | 'Completed' | 'ExpiringSoon' | 'Expired';
export interface Enrollment {
  id: string; courseId: string; courseTitle: string; category: CourseCategory; mandatory: boolean; employeeId: string; employeeName: string;
  state: EnrollmentState; dueDate: string | null; assignedAtUtc: string; completedAtUtc: string | null; expiresOn: string | null;
}

// ---------- Engagement ----------
export type AnnouncementCategory = string;
export interface Announcement { id: string; title: string; body: string; category: AnnouncementCategory; pinned: boolean; author: string; publishedAtUtc: string; }
export interface Survey { id: string; question: string; kind: 'ENps' | 'Rating'; minScore: number; maxScore: number; closesOn: string; isOpen: boolean; answered: boolean; responses: number; }
export interface SurveyResults {
  question: string; kind: string; responses: number; hidden: boolean; threshold?: number; average?: number; enps?: number | null;
  distribution?: { score: number; count: number }[]; comments?: string[];
}
