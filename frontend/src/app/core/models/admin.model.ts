export interface Department {
  id: string;
  name: string;
  code: string;
  isActive: boolean;
}

export interface Shift {
  id: string;
  name: string;
  startTime: string;
  endTime: string;
  gracePeriodMinutes: number;
  requiredMinutes: number;
  isActive: boolean;
}

export interface Employee {
  id: string;
  employeeCode: string;
  firstName: string;
  lastName: string;
  email: string;
  departmentId: string;
  departmentName: string;
  supervisorId: string | null;
  supervisorName: string;
  shiftId: string | null;
  shiftName: string;
  employmentStatus: number;
  roles: string[];
}

export interface EmployeeCreateOrUpdate {
  employeeCode: string;
  firstName: string;
  lastName: string;
  email: string;
  password?: string;
  departmentId: string;
  supervisorId?: string | null;
  shiftId?: string | null;
  employmentStatus: number;
  roles: string[];
}
