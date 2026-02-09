export type UserRole = 'Admin' | 'HR' | 'Supervisor' | 'Employee';

export interface UserProfile {
  userId: string;
  employeeId: string | null;
  employeeCode: string;
  name: string;
  email: string;
  department: string;
  supervisorId: string | null;
  employmentStatus: number;
  roles: UserRole[];
}

export interface LoginResponse {
  accessToken: string;
  expiresAtUtc: string;
  profile: UserProfile;
}
