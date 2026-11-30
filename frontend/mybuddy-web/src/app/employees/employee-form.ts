import { HttpErrorResponse } from '@angular/common/http';
import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatSnackBar, MatSnackBarModule } from '@angular/material/snack-bar';
import { EmployeeApiService } from '../core/employees/employee-api.service';
import { EmployeeDto, EmployeeInput, EmploymentType } from '../core/employees/employee.models';

@Component({
  imports: [
    MatButtonModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    MatSnackBarModule,
    ReactiveFormsModule,
    RouterLink,
  ],
  selector: 'app-employee-form',
  styleUrl: './employee-form.scss',
  templateUrl: './employee-form.html',
})
export class EmployeeFormPage {
  private readonly formBuilder = inject(FormBuilder);
  private readonly api = inject(EmployeeApiService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly snackBar = inject(MatSnackBar);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly employeeId = this.route.snapshot.paramMap.get('id');
  protected readonly loading = signal(false);
  protected readonly saving = signal(false);
  protected readonly error = signal('');
  protected readonly managers = signal<EmployeeDto[]>([]);
  protected readonly form = this.formBuilder.nonNullable.group({
    firstName: ['', [Validators.required, Validators.maxLength(100)]],
    lastName: ['', [Validators.required, Validators.maxLength(100)]],
    email: ['', [Validators.required, Validators.email, Validators.maxLength(256)]],
    phoneNumber: ['', [Validators.maxLength(32)]],
    department: ['', [Validators.required, Validators.maxLength(100)]],
    designation: ['', [Validators.required, Validators.maxLength(100)]],
    managerId: [''],
    employmentType: ['FullTime' as EmploymentType, [Validators.required]],
    hireDate: [new Date().toISOString().slice(0, 10), [Validators.required]],
  });

  constructor() {
    this.api
      .list({ status: 'Active', page: 1, pageSize: 100 })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (result) => this.managers.set(result.items.filter((employee) => employee.id !== this.employeeId)),
        error: () => this.error.set('Reporting managers could not be loaded.'),
      });

    if (this.employeeId) {
      this.loading.set(true);
      this.api
        .get(this.employeeId)
        .pipe(takeUntilDestroyed(this.destroyRef))
        .subscribe({
          next: ({ employee }) => {
            this.form.patchValue({
              firstName: employee.firstName,
              lastName: employee.lastName,
              email: employee.email,
              phoneNumber: employee.phoneNumber ?? '',
              department: employee.department,
              designation: employee.designation,
              managerId: employee.managerId ?? '',
              employmentType: employee.employmentType,
              hireDate: employee.hireDate,
            });
            this.loading.set(false);
          },
          error: () => {
            this.loading.set(false);
            this.error.set('This employee could not be loaded.');
          },
        });
    }
  }

  protected save(): void {
    if (this.form.invalid || this.saving()) {
      this.form.markAllAsTouched();
      return;
    }

    const value = this.form.getRawValue();
    const employee: EmployeeInput = {
      ...value,
      phoneNumber: value.phoneNumber.trim() || null,
      managerId: value.managerId || null,
      hireDate: value.hireDate,
    };
    this.saving.set(true);
    this.error.set('');
    const request = this.employeeId
      ? this.api.update(this.employeeId, employee)
      : this.api.create(employee);

    request.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (result) => {
        this.saving.set(false);
        this.snackBar.open(this.employeeId ? 'Employee updated.' : 'Employee added.', 'Close', { duration: 3000 });
        void this.router.navigate(['/employees', result.id]);
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.error.set(this.describeError(error));
      },
    });
  }

  private describeError(error: unknown): string {
    if (error instanceof HttpErrorResponse) {
      const errors = error.error?.errors as Record<string, string[]> | undefined;
      if (errors) return Object.values(errors).flat().join(' ');
      if (error.status === 409) return 'An employee with these details already exists. Reload the page and try again.';
    }
    return 'The employee could not be saved. Check the form and try again.';
  }
}
