export type AttendanceStatus = 'Present' | 'Absent' | 'Leave' | 'Holiday';

export interface AttendanceRecord {
  id: string;
  employeeId: string;
  employeeNumber: string;
  employeeName: string;
  department: string;
  workDate: string;
  status: AttendanceStatus;
  checkInAtUtc: string | null;
  checkOutAtUtc: string | null;
  note: string | null;
  createdAtUtc: string;
  createdBy: string;
  updatedAtUtc: string | null;
  updatedBy: string | null;
}

export interface AttendanceSummary {
  totalRecords: number;
  present: number;
  absent: number;
  leave: number;
  holiday: number;
}

export interface AttendancePage {
  items: AttendanceRecord[];
  page: number;
  pageSize: number;
  totalCount: number;
  summary: AttendanceSummary;
}

export interface AttendanceInput {
  status: AttendanceStatus;
  checkInAtUtc: string | null;
  checkOutAtUtc: string | null;
  note: string | null;
}

export interface CreateAttendanceInput extends AttendanceInput {
  employeeId: string;
  workDate: string;
}
