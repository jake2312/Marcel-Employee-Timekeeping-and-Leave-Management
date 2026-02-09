import { Component, OnInit } from '@angular/core';
import { forkJoin } from 'rxjs';
import { finalize } from 'rxjs/operators';
import { LeaveBalance, LeaveRequest } from '../../../../core/models/leave.model';
import { AttendanceSession } from '../../../../core/models/timekeeping.model';
import { LeaveService } from '../../../../core/services/leave.service';
import { TimekeepingService } from '../../../../core/services/timekeeping.service';

@Component({
  selector: 'app-dashboard',
  standalone: false,
  templateUrl: './dashboard.html',
  styleUrl: './dashboard.scss'
})
export class Dashboard implements OnInit {
  protected loading = true;

  protected workedMinutesToday = 0;
  protected isClockedIn = false;
  protected recentSessions: AttendanceSession[] = [];
  protected balances: LeaveBalance[] = [];
  protected recentRequests: LeaveRequest[] = [];

  constructor(
    private readonly timekeepingService: TimekeepingService,
    private readonly leaveService: LeaveService
  ) {}

  ngOnInit(): void {
    this.loadDashboard();
  }

  protected get workedHoursText(): string {
    return (this.workedMinutesToday / 60).toFixed(2);
  }

  private loadDashboard(): void {
    const to = new Date();
    const from = new Date();
    from.setDate(from.getDate() - 14);

    forkJoin({
      sessions: this.timekeepingService.getMy(from.toISOString(), to.toISOString()),
      balances: this.leaveService.getMyBalances(),
      requests: this.leaveService.getMyRequests()
    })
      .pipe(finalize(() => (this.loading = false)))
      .subscribe(({ sessions, balances, requests }) => {
        this.recentSessions = sessions.slice(0, 5);
        this.balances = balances.slice(0, 3);
        this.recentRequests = requests.slice(0, 5);
        this.computeTodayMetrics(sessions);
      });
  }

  private computeTodayMetrics(sessions: AttendanceSession[]): void {
    const today = new Date().toISOString().slice(0, 10);
    const todaySessions = sessions.filter((item) => item.workDate === today);

    this.isClockedIn = todaySessions.some((item) => !item.clockOutUtc);
    this.workedMinutesToday = todaySessions
      .filter((item) => !!item.clockOutUtc)
      .reduce((total, item) => {
        const start = new Date(item.clockInUtc).getTime();
        const end = new Date(item.clockOutUtc as string).getTime();
        return total + Math.max(0, Math.round((end - start) / 60000));
      }, 0);
  }
}
