import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { map, Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ApiResponse, PagedPayload } from '../models/api-response.model';
import {
  Department,
  Employee,
  EmployeeCreateOrUpdate,
  Shift
} from '../models/admin.model';
import { LeaveType } from '../models/leave.model';

@Injectable({ providedIn: 'root' })
export class AdminService {
  private readonly employeesBaseUrl = `${environment.apiBaseUrl}/employees`;
  private readonly departmentsBaseUrl = `${environment.apiBaseUrl}/departments`;
  private readonly shiftsBaseUrl = `${environment.apiBaseUrl}/shifts`;
  private readonly leaveTypesBaseUrl = `${environment.apiBaseUrl}/leave-types`;

  constructor(private readonly http: HttpClient) {}

  getEmployees(
    pageNumber = 1,
    pageSize = 20,
    departmentId?: string,
    search?: string
  ): Observable<PagedPayload<Employee>> {
    let params = new HttpParams()
      .set('pageNumber', String(pageNumber))
      .set('pageSize', String(pageSize));

    if (departmentId) {
      params = params.set('departmentId', departmentId);
    }

    if (search) {
      params = params.set('search', search);
    }

    return this.http
      .get<ApiResponse<PagedPayload<Employee>>>(this.employeesBaseUrl, { params })
      .pipe(map((response) => this.unwrap(response)));
  }

  createEmployee(payload: EmployeeCreateOrUpdate): Observable<Employee> {
    return this.http
      .post<ApiResponse<Employee>>(this.employeesBaseUrl, payload)
      .pipe(map((response) => this.unwrap(response)));
  }

  updateEmployee(id: string, payload: EmployeeCreateOrUpdate): Observable<Employee> {
    return this.http
      .put<ApiResponse<Employee>>(`${this.employeesBaseUrl}/${id}`, payload)
      .pipe(map((response) => this.unwrap(response)));
  }

  deleteEmployee(id: string): Observable<null> {
    return this.http
      .delete<ApiResponse<null>>(`${this.employeesBaseUrl}/${id}`)
      .pipe(map((response) => this.unwrap(response)));
  }

  getDepartments(): Observable<Department[]> {
    return this.http
      .get<ApiResponse<Department[]>>(this.departmentsBaseUrl)
      .pipe(map((response) => this.unwrap(response)));
  }

  createDepartment(payload: Omit<Department, 'id'>): Observable<Department> {
    return this.http
      .post<ApiResponse<Department>>(this.departmentsBaseUrl, payload)
      .pipe(map((response) => this.unwrap(response)));
  }

  updateDepartment(id: string, payload: Omit<Department, 'id'>): Observable<Department> {
    return this.http
      .put<ApiResponse<Department>>(`${this.departmentsBaseUrl}/${id}`, payload)
      .pipe(map((response) => this.unwrap(response)));
  }

  deleteDepartment(id: string): Observable<null> {
    return this.http
      .delete<ApiResponse<null>>(`${this.departmentsBaseUrl}/${id}`)
      .pipe(map((response) => this.unwrap(response)));
  }

  getShifts(): Observable<Shift[]> {
    return this.http
      .get<ApiResponse<Shift[]>>(this.shiftsBaseUrl)
      .pipe(map((response) => this.unwrap(response)));
  }

  createShift(payload: Omit<Shift, 'id'>): Observable<Shift> {
    return this.http
      .post<ApiResponse<Shift>>(this.shiftsBaseUrl, payload)
      .pipe(map((response) => this.unwrap(response)));
  }

  updateShift(id: string, payload: Omit<Shift, 'id'>): Observable<Shift> {
    return this.http
      .put<ApiResponse<Shift>>(`${this.shiftsBaseUrl}/${id}`, payload)
      .pipe(map((response) => this.unwrap(response)));
  }

  deleteShift(id: string): Observable<null> {
    return this.http
      .delete<ApiResponse<null>>(`${this.shiftsBaseUrl}/${id}`)
      .pipe(map((response) => this.unwrap(response)));
  }

  getLeaveTypes(): Observable<LeaveType[]> {
    return this.http
      .get<ApiResponse<LeaveType[]>>(this.leaveTypesBaseUrl)
      .pipe(map((response) => this.unwrap(response)));
  }

  createLeaveType(payload: Omit<LeaveType, 'id'>): Observable<LeaveType> {
    return this.http
      .post<ApiResponse<LeaveType>>(this.leaveTypesBaseUrl, payload)
      .pipe(map((response) => this.unwrap(response)));
  }

  updateLeaveType(id: string, payload: Omit<LeaveType, 'id'>): Observable<LeaveType> {
    return this.http
      .put<ApiResponse<LeaveType>>(`${this.leaveTypesBaseUrl}/${id}`, payload)
      .pipe(map((response) => this.unwrap(response)));
  }

  deleteLeaveType(id: string): Observable<null> {
    return this.http
      .delete<ApiResponse<null>>(`${this.leaveTypesBaseUrl}/${id}`)
      .pipe(map((response) => this.unwrap(response)));
  }

  private unwrap<T>(response: ApiResponse<T>): T {
    if (!response.success) {
      throw new Error(response.errors?.join(', ') || response.message || 'Request failed.');
    }

    return response.data;
  }
}
