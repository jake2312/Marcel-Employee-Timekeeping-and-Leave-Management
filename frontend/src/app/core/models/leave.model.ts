export interface LeaveRequest {
  id: string;
  employeeId: string;
  employeeName: string;
  leaveTypeId: string;
  leaveTypeName: string;
  dateFrom: string;
  dateTo: string;
  isHalfDay: boolean;
  requestedDays: number;
  reason: string;
  status: number;
  currentStep: number;
  submittedAtUtc: string;
  finalizedAtUtc: string | null;
}

export interface LeaveBalance {
  leaveTypeId: string;
  leaveTypeName: string;
  year: number;
  allocatedDays: number;
  carriedForwardDays: number;
  usedDays: number;
  remainingDays: number;
}

export interface LeaveType {
  id: string;
  name: string;
  code: string;
  defaultAllocationDays: number;
  isActive: boolean;
}

export interface CreateLeaveRequest {
  leaveTypeId: string;
  dateFrom: string;
  dateTo: string;
  isHalfDay: boolean;
  halfDayPeriod?: number;
  reason: string;
}
