import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { map, Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ApiResponse } from '../models/api-response.model';
import {
  CreateLeaveRequest,
  LeaveBalance,
  LeaveRequest,
  LeaveType
} from '../models/leave.model';

@Injectable({ providedIn: 'root' })
export class LeaveService {
  private readonly leaveBaseUrl = `${environment.apiBaseUrl}/leave`;
  private readonly leaveTypesBaseUrl = `${environment.apiBaseUrl}/leave-types`;

  constructor(private readonly http: HttpClient) {}

  getLeaveTypes(): Observable<LeaveType[]> {
    return this.http
      .get<ApiResponse<LeaveType[]>>(this.leaveTypesBaseUrl)
      .pipe(map((response) => this.unwrap(response)));
  }

  requestLeave(payload: CreateLeaveRequest): Observable<LeaveRequest> {
    return this.http
      .post<ApiResponse<LeaveRequest>>(`${this.leaveBaseUrl}/request`, payload)
      .pipe(map((response) => this.unwrap(response)));
  }

  getMyRequests(): Observable<LeaveRequest[]> {
    return this.http
      .get<ApiResponse<LeaveRequest[]>>(`${this.leaveBaseUrl}/me`)
      .pipe(map((response) => this.unwrap(response)));
  }

  getMyBalances(): Observable<LeaveBalance[]> {
    return this.http
      .get<ApiResponse<LeaveBalance[]>>(`${this.leaveBaseUrl}/balances/me`)
      .pipe(map((response) => this.unwrap(response)));
  }

  getPending(): Observable<LeaveRequest[]> {
    return this.http
      .get<ApiResponse<LeaveRequest[]>>(`${this.leaveBaseUrl}/pending`)
      .pipe(map((response) => this.unwrap(response)));
  }

  approve(id: string, comments: string): Observable<LeaveRequest> {
    return this.http
      .post<ApiResponse<LeaveRequest>>(`${this.leaveBaseUrl}/${id}/approve`, { comments })
      .pipe(map((response) => this.unwrap(response)));
  }

  deny(id: string, comments: string): Observable<LeaveRequest> {
    return this.http
      .post<ApiResponse<LeaveRequest>>(`${this.leaveBaseUrl}/${id}/deny`, { comments })
      .pipe(map((response) => this.unwrap(response)));
  }

  cancel(id: string): Observable<LeaveRequest> {
    return this.http
      .post<ApiResponse<LeaveRequest>>(`${this.leaveBaseUrl}/${id}/cancel`, {})
      .pipe(map((response) => this.unwrap(response)));
  }

  private unwrap<T>(response: ApiResponse<T>): T {
    if (!response.success) {
      throw new Error(response.errors?.join(', ') || response.message || 'Request failed.');
    }

    return response.data;
  }
}
