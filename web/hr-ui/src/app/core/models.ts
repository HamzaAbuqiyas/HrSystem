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

export interface OrgChartNode {
  id: string;
  name: string;
  jobTitle: string;
  departmentName: string;
  reports: OrgChartNode[];
}

export type LeaveType = 'Annual' | 'Sick' | 'Unpaid';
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
export interface LeaveStats { year: number; pendingRequests: number; onLeaveToday: number; byMonth: { month: number; annual: number; sick: number; unpaid: number }[]; }

export type ReviewStatus = 'Draft' | 'Submitted' | 'Acknowledged';
export interface Review {
  id: string; employeeId: string; employeeName: string; reviewerName: string; year: number; quarter: number; rating: number | null;
  strengths: string; improvements: string; goals: string; status: ReviewStatus; employeeComment: string | null;
  createdAtUtc: string; submittedAtUtc: string | null; acknowledgedAtUtc: string | null;
}

export type DocumentCategory = 'Contract' | 'IdDocument' | 'Certificate' | 'Other';
export interface EmployeeDocument { id: string; employeeId: string; category: DocumentCategory; fileName: string; contentType: string; sizeBytes: number; uploadedBy: string; uploadedAtUtc: string; }
