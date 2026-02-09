import { Component, OnInit, inject } from '@angular/core';
import { FormBuilder, Validators } from '@angular/forms';
import { forkJoin, of } from 'rxjs';
import { finalize } from 'rxjs/operators';
import { LeaveRequest, LeaveType, LeaveBalance } from '../../../../core/models/leave.model';
import { AttendanceSession } from '../../../../core/models/timekeeping.model';
import { AuthService } from '../../../../core/services/auth.service';
import { LeaveService } from '../../../../core/services/leave.service';
import { NotificationService } from '../../../../core/services/notification.service';
import { TimekeepingService } from '../../../../core/services/timekeeping.service';

interface CalendarDay {
  iso: string;
  day: number;
  marker: 'none' | 'pending' | 'approved' | 'attendance';
}

@Component({
  selector: 'app-leave',
  standalone: false,
  templateUrl: './leave.html',
  styleUrl: './leave.scss'
})
export class Leave implements OnInit {
  private readonly formBuilder = inject(FormBuilder);

  protected readonly requestForm = this.formBuilder.nonNullable.group({
    leaveTypeId: ['', Validators.required],
    dateFrom: ['', Validators.required],
    dateTo: ['', Validators.required],
    isHalfDay: [false],
    halfDayPeriod: [1],
    reason: ['', [Validators.required, Validators.maxLength(1000)]]
  });

  protected loading = true;
  protected processing = false;

  protected leaveTypes: LeaveType[] = [];
  protected balances: LeaveBalance[] = [];
  protected myRequests: LeaveRequest[] = [];
  protected pendingRequests: LeaveRequest[] = [];
  protected calendarDays: CalendarDay[] = [];

  protected readonly myColumns = ['leaveTypeName', 'dateRange', 'requestedDays', 'status', 'actions'];
  protected readonly pendingColumns = ['employeeName', 'leaveTypeName', 'dateRange', 'requestedDays', 'actions'];

  constructor(
    private readonly leaveService: LeaveService,
    private readonly timekeepingService: TimekeepingService,
    private readonly authService: AuthService,
    private readonly notificationService: NotificationService
  ) {}

  ngOnInit(): void {
    this.loadData();
  }

  protected get canApprove(): boolean {
    return this.authService.hasAnyRole(['Supervisor', 'HR', 'Admin']);
  }

  protected submitLeaveRequest(): void {
    if (this.requestForm.invalid) {
      this.requestForm.markAllAsTouched();
      return;
    }

    this.processing = true;
    const payload = this.requestForm.getRawValue();

    this.leaveService
      .requestLeave(payload)
      .pipe(finalize(() => (this.processing = false)))
      .subscribe(() => {
        this.notificationService.success('Leave request submitted.');
        this.requestForm.patchValue({ reason: '', isHalfDay: false, halfDayPeriod: 1 });
        this.loadData();
      });
  }

  protected cancel(request: LeaveRequest): void {
    this.leaveService.cancel(request.id).subscribe(() => {
      this.notificationService.success('Leave request cancelled.');
      this.loadData();
    });
  }

  protected approve(request: LeaveRequest): void {
    this.leaveService.approve(request.id, 'Approved via Marcel UI').subscribe(() => {
      this.notificationService.success('Leave request approved.');
      this.loadData();
    });
  }

  protected deny(request: LeaveRequest): void {
    this.leaveService.deny(request.id, 'Denied via Marcel UI').subscribe(() => {
      this.notificationService.success('Leave request denied.');
      this.loadData();
    });
  }

  protected statusLabel(status: number): string {
    switch (status) {
      case 1:
        return 'Pending';
      case 2:
        return 'Approved';
      case 3:
        return 'Denied';
      case 4:
        return 'Cancelled';
      default:
        return 'Unknown';
    }
  }

  protected toRange(request: LeaveRequest): string {
    return `${request.dateFrom} - ${request.dateTo}`;
  }

  private loadData(): void {
    this.loading = true;

    const pending$ = this.canApprove ? this.leaveService.getPending() : of([] as LeaveRequest[]);
    const monthStart = new Date(new Date().getFullYear(), new Date().getMonth(), 1);
    const monthEnd = new Date(new Date().getFullYear(), new Date().getMonth() + 1, 0);

    forkJoin({
      leaveTypes: this.leaveService.getLeaveTypes(),
      balances: this.leaveService.getMyBalances(),
      myRequests: this.leaveService.getMyRequests(),
      pending: pending$,
      attendance: this.timekeepingService.getMy(monthStart.toISOString(), monthEnd.toISOString())
    })
      .pipe(finalize(() => (this.loading = false)))
      .subscribe(({ leaveTypes, balances, myRequests, pending, attendance }) => {
        this.leaveTypes = leaveTypes;
        this.balances = balances;
        this.myRequests = myRequests;
        this.pendingRequests = pending;
        this.buildCalendar(myRequests, attendance);
      });
  }

  private buildCalendar(requests: LeaveRequest[], sessions: AttendanceSession[]): void {
    const now = new Date();
    const monthStart = new Date(now.getFullYear(), now.getMonth(), 1);
    const monthEnd = new Date(now.getFullYear(), now.getMonth() + 1, 0);

    const days: CalendarDay[] = [];

    for (let day = 1; day <= monthEnd.getDate(); day += 1) {
      const date = new Date(now.getFullYear(), now.getMonth(), day);
      const iso = date.toISOString().slice(0, 10);

      const approved = requests.some(
        (item) => item.status === 2 && this.inDateRange(iso, item.dateFrom, item.dateTo)
      );
      const pending = requests.some(
        (item) => item.status === 1 && this.inDateRange(iso, item.dateFrom, item.dateTo)
      );
      const attendance = sessions.some((item) => item.workDate === iso);

      days.push({
        iso,
        day,
        marker: approved ? 'approved' : pending ? 'pending' : attendance ? 'attendance' : 'none'
      });
    }

    this.calendarDays = days;
  }

  private inDateRange(value: string, start: string, end: string): boolean {
    return value >= start && value <= end;
  }
}
