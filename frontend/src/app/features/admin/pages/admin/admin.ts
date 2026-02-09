import { Component, OnInit, inject } from '@angular/core';
import { FormBuilder, Validators } from '@angular/forms';
import { forkJoin } from 'rxjs';
import { finalize } from 'rxjs/operators';
import { Department, Employee, EmployeeCreateOrUpdate, Shift } from '../../../../core/models/admin.model';
import { LeaveType } from '../../../../core/models/leave.model';
import { AdminService } from '../../../../core/services/admin.service';
import { NotificationService } from '../../../../core/services/notification.service';

@Component({
  selector: 'app-admin',
  standalone: false,
  templateUrl: './admin.html',
  styleUrl: './admin.scss'
})
export class Admin implements OnInit {
  private readonly formBuilder = inject(FormBuilder);

  protected loading = true;

  protected departments: Department[] = [];
  protected shifts: Shift[] = [];
  protected leaveTypes: LeaveType[] = [];
  protected employees: Employee[] = [];

  protected employeeEditId: string | null = null;
  protected departmentEditId: string | null = null;
  protected shiftEditId: string | null = null;
  protected leaveTypeEditId: string | null = null;

  protected readonly roleOptions = ['Employee', 'Supervisor', 'HR', 'Admin'];

  protected readonly employeeForm = this.formBuilder.nonNullable.group({
    employeeCode: ['', Validators.required],
    firstName: ['', Validators.required],
    lastName: ['', Validators.required],
    email: ['', [Validators.required, Validators.email]],
    password: ['Passw0rd!', [Validators.minLength(8)]],
    departmentId: ['', Validators.required],
    supervisorId: [''],
    shiftId: [''],
    employmentStatus: [1],
    roles: this.formBuilder.nonNullable.control<string[]>(['Employee'])
  });

  protected readonly departmentForm = this.formBuilder.nonNullable.group({
    name: ['', Validators.required],
    code: ['', Validators.required],
    isActive: [true]
  });

  protected readonly shiftForm = this.formBuilder.nonNullable.group({
    name: ['', Validators.required],
    startTime: ['08:00', Validators.required],
    endTime: ['17:00', Validators.required],
    gracePeriodMinutes: [10, Validators.required],
    requiredMinutes: [480, Validators.required],
    isActive: [true]
  });

  protected readonly leaveTypeForm = this.formBuilder.nonNullable.group({
    name: ['', Validators.required],
    code: ['', Validators.required],
    defaultAllocationDays: [10, Validators.required],
    isActive: [true]
  });

  constructor(
    private readonly adminService: AdminService,
    private readonly notificationService: NotificationService
  ) {}

  ngOnInit(): void {
    this.loadAll();
  }

  protected saveEmployee(): void {
    if (this.employeeForm.invalid) {
      this.employeeForm.markAllAsTouched();
      return;
    }

    const raw = this.employeeForm.getRawValue();

    const payload: EmployeeCreateOrUpdate = {
      employeeCode: raw.employeeCode,
      firstName: raw.firstName,
      lastName: raw.lastName,
      email: raw.email,
      password: raw.password,
      departmentId: raw.departmentId,
      supervisorId: raw.supervisorId || null,
      shiftId: raw.shiftId || null,
      employmentStatus: Number(raw.employmentStatus),
      roles: raw.roles
    };

    const request$ = this.employeeEditId
      ? this.adminService.updateEmployee(this.employeeEditId, payload)
      : this.adminService.createEmployee(payload);

    request$.subscribe(() => {
      this.notificationService.success(this.employeeEditId ? 'Employee updated.' : 'Employee created.');
      this.resetEmployeeForm();
      this.loadAll();
    });
  }

  protected editEmployee(employee: Employee): void {
    this.employeeEditId = employee.id;
    this.employeeForm.patchValue({
      employeeCode: employee.employeeCode,
      firstName: employee.firstName,
      lastName: employee.lastName,
      email: employee.email,
      password: '',
      departmentId: employee.departmentId,
      supervisorId: employee.supervisorId ?? '',
      shiftId: employee.shiftId ?? '',
      employmentStatus: employee.employmentStatus,
      roles: employee.roles
    });
  }

  protected deactivateEmployee(employee: Employee): void {
    this.adminService.deleteEmployee(employee.id).subscribe(() => {
      this.notificationService.success('Employee deactivated.');
      this.loadAll();
    });
  }

  protected saveDepartment(): void {
    if (this.departmentForm.invalid) {
      this.departmentForm.markAllAsTouched();
      return;
    }

    const payload = this.departmentForm.getRawValue();

    const request$ = this.departmentEditId
      ? this.adminService.updateDepartment(this.departmentEditId, payload)
      : this.adminService.createDepartment(payload);

    request$.subscribe(() => {
      this.notificationService.success(this.departmentEditId ? 'Department updated.' : 'Department created.');
      this.resetDepartmentForm();
      this.loadAll();
    });
  }

  protected editDepartment(department: Department): void {
    this.departmentEditId = department.id;
    this.departmentForm.patchValue({
      name: department.name,
      code: department.code,
      isActive: department.isActive
    });
  }

  protected deleteDepartment(department: Department): void {
    this.adminService.deleteDepartment(department.id).subscribe(() => {
      this.notificationService.success('Department deleted.');
      this.loadAll();
    });
  }

  protected saveShift(): void {
    if (this.shiftForm.invalid) {
      this.shiftForm.markAllAsTouched();
      return;
    }

    const raw = this.shiftForm.getRawValue();

    const payload = {
      name: raw.name,
      startTime: this.normalizeTime(raw.startTime),
      endTime: this.normalizeTime(raw.endTime),
      gracePeriodMinutes: Number(raw.gracePeriodMinutes),
      requiredMinutes: Number(raw.requiredMinutes),
      isActive: raw.isActive
    };

    const request$ = this.shiftEditId
      ? this.adminService.updateShift(this.shiftEditId, payload)
      : this.adminService.createShift(payload);

    request$.subscribe(() => {
      this.notificationService.success(this.shiftEditId ? 'Shift updated.' : 'Shift created.');
      this.resetShiftForm();
      this.loadAll();
    });
  }

  protected editShift(shift: Shift): void {
    this.shiftEditId = shift.id;
    this.shiftForm.patchValue({
      name: shift.name,
      startTime: this.asInputTime(shift.startTime),
      endTime: this.asInputTime(shift.endTime),
      gracePeriodMinutes: shift.gracePeriodMinutes,
      requiredMinutes: shift.requiredMinutes,
      isActive: shift.isActive
    });
  }

  protected deleteShift(shift: Shift): void {
    this.adminService.deleteShift(shift.id).subscribe(() => {
      this.notificationService.success('Shift deleted.');
      this.loadAll();
    });
  }

  protected saveLeaveType(): void {
    if (this.leaveTypeForm.invalid) {
      this.leaveTypeForm.markAllAsTouched();
      return;
    }

    const payload = this.leaveTypeForm.getRawValue();

    const request$ = this.leaveTypeEditId
      ? this.adminService.updateLeaveType(this.leaveTypeEditId, payload)
      : this.adminService.createLeaveType(payload);

    request$.subscribe(() => {
      this.notificationService.success(this.leaveTypeEditId ? 'Leave type updated.' : 'Leave type created.');
      this.resetLeaveTypeForm();
      this.loadAll();
    });
  }

  protected editLeaveType(leaveType: LeaveType): void {
    this.leaveTypeEditId = leaveType.id;
    this.leaveTypeForm.patchValue({
      name: leaveType.name,
      code: leaveType.code,
      defaultAllocationDays: leaveType.defaultAllocationDays,
      isActive: leaveType.isActive
    });
  }

  protected deleteLeaveType(leaveType: LeaveType): void {
    this.adminService.deleteLeaveType(leaveType.id).subscribe(() => {
      this.notificationService.success('Leave type removed/deactivated.');
      this.loadAll();
    });
  }

  protected resetEmployeeForm(): void {
    this.employeeEditId = null;
    this.employeeForm.reset({
      employeeCode: '',
      firstName: '',
      lastName: '',
      email: '',
      password: 'Passw0rd!',
      departmentId: '',
      supervisorId: '',
      shiftId: '',
      employmentStatus: 1,
      roles: ['Employee']
    });
  }

  protected resetDepartmentForm(): void {
    this.departmentEditId = null;
    this.departmentForm.reset({ name: '', code: '', isActive: true });
  }

  protected resetShiftForm(): void {
    this.shiftEditId = null;
    this.shiftForm.reset({
      name: '',
      startTime: '08:00',
      endTime: '17:00',
      gracePeriodMinutes: 10,
      requiredMinutes: 480,
      isActive: true
    });
  }

  protected resetLeaveTypeForm(): void {
    this.leaveTypeEditId = null;
    this.leaveTypeForm.reset({
      name: '',
      code: '',
      defaultAllocationDays: 10,
      isActive: true
    });
  }

  private loadAll(): void {
    this.loading = true;

    forkJoin({
      departments: this.adminService.getDepartments(),
      shifts: this.adminService.getShifts(),
      leaveTypes: this.adminService.getLeaveTypes(),
      employees: this.adminService.getEmployees(1, 300)
    })
      .pipe(finalize(() => (this.loading = false)))
      .subscribe(({ departments, shifts, leaveTypes, employees }) => {
        this.departments = departments;
        this.shifts = shifts;
        this.leaveTypes = leaveTypes;
        this.employees = employees.items;
      });
  }

  private normalizeTime(value: string): string {
    return value.length === 5 ? `${value}:00` : value;
  }

  private asInputTime(value: string): string {
    return value.slice(0, 5);
  }
}
