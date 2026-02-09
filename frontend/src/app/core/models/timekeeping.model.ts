export interface AttendanceSession {
  id: string;
  employeeId: string;
  workDate: string;
  clockInUtc: string;
  clockOutUtc: string | null;
  status: number;
  isManuallyClosed: boolean;
  closedReason: string | null;
  method: string;
  notes: string | null;
}

export interface ClockActionRequest {
  method: string;
  deviceInfo?: string;
  notes?: string;
}

export interface CloseOpenSessionRequest {
  employeeId: string;
  clockOutUtc?: string;
  reason: string;
  notes?: string;
}
