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
