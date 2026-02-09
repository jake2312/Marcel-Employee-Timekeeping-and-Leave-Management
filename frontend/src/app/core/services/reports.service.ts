import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { map, Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ApiResponse, PagedPayload } from '../models/api-response.model';
import {
  AttendanceFilter,
  AttendanceReportRow,
  LateUndertimeReportRow
} from '../models/report.model';

@Injectable({ providedIn: 'root' })
export class ReportsService {
  private readonly baseUrl = `${environment.apiBaseUrl}/reports`;

  constructor(private readonly http: HttpClient) {}

  getAttendance(filter: AttendanceFilter): Observable<PagedPayload<AttendanceReportRow>> {
    let params = new HttpParams()
      .set('from', filter.from)
      .set('to', filter.to)
      .set('pageNumber', String(filter.pageNumber ?? 1))
      .set('pageSize', String(filter.pageSize ?? 20));

    if (filter.departmentId) {
      params = params.set('departmentId', filter.departmentId);
    }

    if (filter.employeeId) {
      params = params.set('employeeId', filter.employeeId);
    }

    return this.http
      .get<ApiResponse<PagedPayload<AttendanceReportRow>>>(`${this.baseUrl}/attendance`, { params })
      .pipe(map((response) => this.unwrap(response)));
  }

  exportAttendanceCsv(filter: AttendanceFilter): Observable<Blob> {
    let params = new HttpParams()
      .set('from', filter.from)
      .set('to', filter.to)
      .set('export', 'csv')
      .set('pageNumber', String(filter.pageNumber ?? 1))
      .set('pageSize', String(filter.pageSize ?? 1000));

    if (filter.departmentId) {
      params = params.set('departmentId', filter.departmentId);
    }

    if (filter.employeeId) {
      params = params.set('employeeId', filter.employeeId);
    }

    return this.http.get(`${this.baseUrl}/attendance`, { params, responseType: 'blob' });
  }

  getLateUndertimes(from: string, to: string): Observable<LateUndertimeReportRow[]> {
    const params = new HttpParams().set('from', from).set('to', to);

    return this.http
      .get<ApiResponse<LateUndertimeReportRow[]>>(`${this.baseUrl}/lates-undertimes`, { params })
      .pipe(map((response) => this.unwrap(response)));
  }

  private unwrap<T>(response: ApiResponse<T>): T {
    if (!response.success) {
      throw new Error(response.errors?.join(', ') || response.message || 'Request failed.');
    }

    return response.data;
  }
}
