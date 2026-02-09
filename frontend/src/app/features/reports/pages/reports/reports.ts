import { Component, OnInit, inject } from '@angular/core';
import { FormBuilder } from '@angular/forms';
import { forkJoin } from 'rxjs';
import { finalize } from 'rxjs/operators';
import { Department, Employee } from '../../../../core/models/admin.model';
import { PagedPayload } from '../../../../core/models/api-response.model';
import {
  AttendanceFilter,
  AttendanceReportRow,
  LateUndertimeReportRow
} from '../../../../core/models/report.model';
import { AdminService } from '../../../../core/services/admin.service';
import { NotificationService } from '../../../../core/services/notification.service';
import { ReportsService } from '../../../../core/services/reports.service';

@Component({
  selector: 'app-reports',
  standalone: false,
  templateUrl: './reports.html',
  styleUrl: './reports.scss'
})
export class Reports implements OnInit {
  private readonly formBuilder = inject(FormBuilder);

  protected readonly filterForm = this.formBuilder.nonNullable.group({
    departmentId: [''],
    employeeId: [''],
    from: [this.toDateInput(this.addDays(-30))],
    to: [this.toDateInput(new Date())]
  });

  protected departments: Department[] = [];
  protected employees: Employee[] = [];

  protected attendanceRows: AttendanceReportRow[] = [];
  protected lateRows: LateUndertimeReportRow[] = [];

  protected loading = true;

  protected pageNumber = 1;
  protected pageSize = 20;
  protected totalCount = 0;

  protected get totalPages(): number {
    return Math.max(1, Math.ceil(this.totalCount / this.pageSize));
  }

  protected readonly attendanceColumns = [
    'employeeCode',
    'employeeName',
    'departmentName',
    'workDate',
    'totalWorkedMinutes',
    'lateMinutes',
    'undertimeMinutes',
    'status'
  ];

  protected readonly lateColumns = [
    'employeeCode',
    'employeeName',
    'totalLateMinutes',
    'totalUndertimeMinutes',
    'incompleteDays'
  ];

  constructor(
    private readonly reportsService: ReportsService,
    private readonly adminService: AdminService,
    private readonly notificationService: NotificationService
  ) {}

  ngOnInit(): void {
    this.loadInitialData();
  }

  protected run(): void {
    this.pageNumber = 1;
    this.loadReport();
  }

  protected previousPage(): void {
    if (this.pageNumber <= 1) {
      return;
    }

    this.pageNumber -= 1;
    this.loadReport();
  }

  protected nextPage(): void {
    const maxPage = Math.ceil(this.totalCount / this.pageSize);
    if (this.pageNumber >= maxPage) {
      return;
    }

    this.pageNumber += 1;
    this.loadReport();
  }

  protected exportCsv(): void {
    const filter = this.buildFilter();

    this.reportsService.exportAttendanceCsv(filter).subscribe((blob) => {
      const url = window.URL.createObjectURL(blob);
      const anchor = document.createElement('a');
      anchor.href = url;
      anchor.download = `attendance-report-${new Date().toISOString().slice(0, 10)}.csv`;
      anchor.click();
      window.URL.revokeObjectURL(url);
    });
  }

  private loadInitialData(): void {
    this.loading = true;

    forkJoin({
      departments: this.adminService.getDepartments(),
      employees: this.adminService.getEmployees(1, 250)
    })
      .pipe(finalize(() => (this.loading = false)))
      .subscribe(({ departments, employees }) => {
        this.departments = departments;
        this.employees = employees.items;
        this.loadReport();
      });
  }

  private loadReport(): void {
    this.loading = true;

    const filter = this.buildFilter();

    forkJoin({
      attendance: this.reportsService.getAttendance(filter),
      late: this.reportsService.getLateUndertimes(filter.from, filter.to)
    })
      .pipe(finalize(() => (this.loading = false)))
      .subscribe({
        next: ({ attendance, late }) => {
          this.attendanceRows = attendance.items;
          this.totalCount = attendance.totalCount;
          this.lateRows = late;
        },
        error: () => {
          this.notificationService.error('Failed to load reports.');
        }
      });
  }

  private buildFilter(): AttendanceFilter {
    const value = this.filterForm.getRawValue();

    return {
      departmentId: value.departmentId || undefined,
      employeeId: value.employeeId || undefined,
      from: value.from,
      to: value.to,
      pageNumber: this.pageNumber,
      pageSize: this.pageSize
    };
  }

  private toDateInput(date: Date): string {
    return date.toISOString().slice(0, 10);
  }

  private addDays(days: number): Date {
    const now = new Date();
    now.setDate(now.getDate() + days);
    return now;
  }
}
