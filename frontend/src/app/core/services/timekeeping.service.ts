import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { map, Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ApiResponse } from '../models/api-response.model';
import {
  AttendanceSession,
  ClockActionRequest,
  CloseOpenSessionRequest
} from '../models/timekeeping.model';

@Injectable({ providedIn: 'root' })
export class TimekeepingService {
  private readonly baseUrl = `${environment.apiBaseUrl}/timekeeping`;

  constructor(private readonly http: HttpClient) {}

  clockIn(payload: ClockActionRequest): Observable<AttendanceSession> {
    return this.http
      .post<ApiResponse<AttendanceSession>>(`${this.baseUrl}/clock-in`, payload)
      .pipe(map((response) => this.unwrap(response)));
  }

  clockOut(payload: ClockActionRequest): Observable<AttendanceSession> {
    return this.http
      .post<ApiResponse<AttendanceSession>>(`${this.baseUrl}/clock-out`, payload)
      .pipe(map((response) => this.unwrap(response)));
  }

  getMy(from: string, to: string): Observable<AttendanceSession[]> {
    const params = new HttpParams().set('from', from).set('to', to);

    return this.http
      .get<ApiResponse<AttendanceSession[]>>(`${this.baseUrl}/me`, { params })
      .pipe(map((response) => this.unwrap(response)));
  }

  getEmployee(employeeId: string, from: string, to: string): Observable<AttendanceSession[]> {
    const params = new HttpParams().set('from', from).set('to', to);

    return this.http
      .get<ApiResponse<AttendanceSession[]>>(`${this.baseUrl}/employee/${employeeId}`, { params })
      .pipe(map((response) => this.unwrap(response)));
  }

  closeOpenSession(payload: CloseOpenSessionRequest): Observable<AttendanceSession> {
    return this.http
      .post<ApiResponse<AttendanceSession>>(`${this.baseUrl}/admin/close-open-session`, payload)
      .pipe(map((response) => this.unwrap(response)));
  }

  private unwrap<T>(response: ApiResponse<T>): T {
    if (!response.success) {
      throw new Error(response.errors?.join(', ') || response.message || 'Request failed.');
    }

    return response.data;
  }
}
