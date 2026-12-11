// The shapes of the JSON our APIs return (same names as the C# DTOs, in camelCase).

export interface TokenResponse { accessToken: string; expiresAtUtc: string; }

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
