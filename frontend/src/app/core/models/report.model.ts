export interface AttendanceReportRow {
  employeeId: string;
  employeeCode: string;
  employeeName: string;
  departmentName: string;
  workDate: string;
  totalWorkedMinutes: number;
  lateMinutes: number;
  undertimeMinutes: number;
  overtimeMinutes: number;
  status: string;
}

export interface LateUndertimeReportRow {
  employeeId: string;
  employeeCode: string;
  employeeName: string;
  totalLateMinutes: number;
  totalUndertimeMinutes: number;
  incompleteDays: number;
}

export interface AttendanceFilter {
  departmentId?: string;
  employeeId?: string;
  from: string;
  to: string;
  pageNumber?: number;
  pageSize?: number;
}
