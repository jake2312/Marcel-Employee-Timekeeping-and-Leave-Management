import { Component, OnInit, inject } from '@angular/core';
import { FormBuilder } from '@angular/forms';
import { finalize } from 'rxjs/operators';
import { AttendanceSession } from '../../../../core/models/timekeeping.model';
import { NotificationService } from '../../../../core/services/notification.service';
import { TimekeepingService } from '../../../../core/services/timekeeping.service';

@Component({
  selector: 'app-timekeeping',
  standalone: false,
  templateUrl: './timekeeping.html',
  styleUrl: './timekeeping.scss'
})
export class Timekeeping implements OnInit {
  private readonly formBuilder = inject(FormBuilder);

  protected readonly actionForm = this.formBuilder.group({
    deviceInfo: ['Web Browser'],
    notes: ['']
  });

  protected sessions: AttendanceSession[] = [];
  protected loading = true;
  protected processing = false;

  protected readonly columns = ['workDate', 'clockInUtc', 'clockOutUtc', 'status', 'notes'];

  constructor(
    private readonly timekeepingService: TimekeepingService,
    private readonly notificationService: NotificationService
  ) {}

  ngOnInit(): void {
    this.loadHistory();
  }

  protected get openSession(): AttendanceSession | undefined {
    return this.sessions.find((item) => !item.clockOutUtc);
  }

  protected clockIn(): void {
    this.processing = true;

    this.timekeepingService
      .clockIn({
        method: 'web',
        deviceInfo: this.actionForm.controls.deviceInfo.value ?? undefined,
        notes: this.actionForm.controls.notes.value ?? undefined
      })
      .pipe(finalize(() => (this.processing = false)))
      .subscribe(() => {
        this.notificationService.success('Clock-in captured.');
        this.actionForm.controls.notes.reset('');
        this.loadHistory();
      });
  }

  protected clockOut(): void {
    this.processing = true;

    this.timekeepingService
      .clockOut({
        method: 'web',
        deviceInfo: this.actionForm.controls.deviceInfo.value ?? undefined,
        notes: this.actionForm.controls.notes.value ?? undefined
      })
      .pipe(finalize(() => (this.processing = false)))
      .subscribe(() => {
        this.notificationService.success('Clock-out captured.');
        this.actionForm.controls.notes.reset('');
        this.loadHistory();
      });
  }

  protected loadHistory(): void {
    this.loading = true;

    const to = new Date();
    const from = new Date();
    from.setDate(from.getDate() - 30);

    this.timekeepingService
      .getMy(from.toISOString(), to.toISOString())
      .pipe(finalize(() => (this.loading = false)))
      .subscribe((sessions) => {
        this.sessions = sessions;
      });
  }
}
