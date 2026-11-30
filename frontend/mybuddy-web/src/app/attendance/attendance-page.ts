import { DatePipe } from '@angular/common';
import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { catchError, debounceTime, distinctUntilChanged, finalize, of, startWith, switchMap } from 'rxjs';
import { AttendanceApiService } from '../core/attendance/attendance-api.service';
import {
  AttendanceInput,
  AttendancePage as AttendancePageResult,
  AttendanceRecord,
  AttendanceStatus,
  CreateAttendanceInput,
} from '../core/attendance/attendance.models';
import { EmployeeApiService } from '../core/employees/employee-api.service';
import { EmployeeDto } from '../core/employees/employee.models';

@Component({
  imports: [DatePipe, MatButtonModule, MatFormFieldModule, MatInputModule, MatSelectModule, ReactiveFormsModule],
  selector: 'app-attendance-page',
  styleUrl: './attendance-page.scss',
  templateUrl: './attendance-page.html',
})
export class AttendancePage {
  private readonly api = inject(AttendanceApiService);
  private readonly employeesApi = inject(EmployeeApiService);
  private readonly destroyRef = inject(DestroyRef);
  protected readonly records = signal<AttendanceRecord[]>([]);
  protected readonly employees = signal<EmployeeDto[]>([]);
  protected readonly summary = signal({ totalRecords: 0, present: 0, absent: 0, leave: 0, holiday: 0 });
  protected readonly loading = signal(false);
  protected readonly saving = signal(false);
  protected readonly error = signal('');
  protected readonly message = signal('');
  protected readonly editingId = signal<string | null>(null);
  protected readonly page = signal(1);
  protected readonly pageSize = 50;
  protected readonly totalCount = signal(0);
  protected readonly fromDate = new FormControl(this.daysAgo(6), { nonNullable: true });
  protected readonly toDate = new FormControl(this.today(), { nonNullable: true });
  protected readonly statusFilter = new FormControl<AttendanceStatus | ''>('', { nonNullable: true });
  protected readonly employeeSearch = new FormControl('', { nonNullable: true });
  protected readonly form = new FormGroup({
    employeeId: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    workDate: new FormControl(this.today(), { nonNullable: true, validators: [Validators.required] }),
    status: new FormControl<AttendanceStatus>('Present', { nonNullable: true }),
    checkInAtUtc: new FormControl('', { nonNullable: true }),
    checkOutAtUtc: new FormControl('', { nonNullable: true }),
    note: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(500)] }),
  });
  protected readonly statusOptions: AttendanceStatus[] = ['Present', 'Absent', 'Leave', 'Holiday'];
  protected readonly Math = Math;

  constructor() {
    this.employeeSearch.valueChanges
      .pipe(
        startWith(''),
        debounceTime(250),
        distinctUntilChanged(),
        switchMap((search) => this.employeesApi.list({
          search: search.trim(),
          status: 'Active',
          page: 1,
          pageSize: 100,
        }).pipe(catchError(() => of(null)))),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (result) => {
          if (!result) {
            this.error.set('Employee list could not be loaded. Refresh and try again.');
            return;
          }
          const currentEmployeeId = this.form.controls.employeeId.value;
          const selected = this.employees().find((employee) => employee.id === currentEmployeeId);
          const employeeOptions = selected && !result.items.some((employee) => employee.id === selected.id)
            ? [selected, ...result.items]
            : result.items;
          this.employees.set(employeeOptions);
          this.error.set('');
          if (!currentEmployeeId && result.items.length > 0) {
            this.form.controls.employeeId.setValue(result.items[0].id);
          }
        },
      });
    this.load();
  }

  protected load(): void {
    if (!this.fromDate.value || !this.toDate.value) {
      this.error.set('Choose a start and end date.');
      return;
    }
    this.loading.set(true);
    this.error.set('');
    this.api
      .list({
        fromDate: this.fromDate.value,
        toDate: this.toDate.value,
        status: this.statusFilter.value,
        page: this.page(),
        pageSize: this.pageSize,
      })
      .pipe(
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (result: AttendancePageResult) => {
          this.records.set(result.items);
          this.summary.set(result.summary);
          this.totalCount.set(result.totalCount);
        },
        error: () => this.error.set('Attendance could not be loaded. Check the date range and try again.'),
      });
  }

  protected applyFilters(): void {
    this.page.set(1);
    this.load();
  }

  protected save(): void {
    this.message.set('');
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const value = this.form.getRawValue();
    const status = value.status;
    const common: AttendanceInput = {
      status,
      checkInAtUtc: status === 'Present' && value.checkInAtUtc ? new Date(value.checkInAtUtc).toISOString() : null,
      checkOutAtUtc: status === 'Present' && value.checkOutAtUtc ? new Date(value.checkOutAtUtc).toISOString() : null,
      note: value.note.trim() || null,
    };
    const id = this.editingId();
    this.saving.set(true);
    const request = id
      ? this.api.update(id, common)
      : this.api.create({ ...common, employeeId: value.employeeId, workDate: value.workDate } satisfies CreateAttendanceInput);
    request
      .pipe(
        finalize(() => this.saving.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: () => {
          this.message.set(id ? 'Attendance correction saved.' : 'Attendance recorded.');
          this.resetForm();
          this.page.set(1);
          this.load();
        },
        error: () => this.error.set('Attendance could not be saved. Check the record for this employee and date, then try again.'),
      });
  }

  protected edit(record: AttendanceRecord): void {
    if (!this.employees().some((employee) => employee.id === record.employeeId)) {
      this.employeeSearch.setValue(record.employeeNumber);
    }
    this.editingId.set(record.id);
    this.form.patchValue({
      employeeId: record.employeeId,
      workDate: record.workDate,
      status: record.status,
      checkInAtUtc: this.toLocalDateTime(record.checkInAtUtc),
      checkOutAtUtc: this.toLocalDateTime(record.checkOutAtUtc),
      note: record.note ?? '',
    });
    this.form.controls.employeeId.disable();
    this.message.set('');
    window.scrollTo({ top: 0, behavior: 'smooth' });
  }

  protected resetForm(): void {
    this.editingId.set(null);
    this.form.controls.employeeId.enable();
    this.form.reset({
      employeeId: this.employees()[0]?.id ?? '',
      workDate: this.today(),
      status: 'Present',
      checkInAtUtc: '',
      checkOutAtUtc: '',
      note: '',
    });
  }

  protected statusChanged(status: AttendanceStatus): void {
    if (status !== 'Present') {
      this.form.controls.checkInAtUtc.setValue('');
      this.form.controls.checkOutAtUtc.setValue('');
    }
  }

  protected goToPage(page: number): void {
    const lastPage = Math.max(1, Math.ceil(this.totalCount() / this.pageSize));
    if (page < 1 || page > lastPage) return;
    this.page.set(page);
    this.load();
  }

  protected employeeLabel(employee: EmployeeDto): string {
    return `${employee.firstName} ${employee.lastName} · ${employee.employeeNumber}`;
  }

  protected statusLabel(status: AttendanceStatus): string {
    return status;
  }

  private today(): string {
    return this.localDate(new Date());
  }

  private daysAgo(days: number): string {
    const date = new Date();
    date.setDate(date.getDate() - days);
    return this.localDate(date);
  }

  private localDate(date: Date): string {
    const year = date.getFullYear();
    const month = String(date.getMonth() + 1).padStart(2, '0');
    const day = String(date.getDate()).padStart(2, '0');
    return `${year}-${month}-${day}`;
  }

  private toLocalDateTime(value: string | null): string {
    if (!value) return '';
    const date = new Date(value);
    return `${this.localDate(date)}T${String(date.getHours()).padStart(2, '0')}:${String(date.getMinutes()).padStart(2, '0')}`;
  }
}
