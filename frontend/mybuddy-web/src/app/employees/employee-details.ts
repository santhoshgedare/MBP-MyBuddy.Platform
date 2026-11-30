import { DatePipe, DecimalPipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatSnackBar, MatSnackBarModule } from '@angular/material/snack-bar';
import { EmployeeApiService } from '../core/employees/employee-api.service';
import { EmployeeDetails, EmployeeDocument, EmployeeStatus } from '../core/employees/employee.models';

@Component({
  imports: [
    DatePipe,
    DecimalPipe,
    MatButtonModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    MatSnackBarModule,
    ReactiveFormsModule,
    RouterLink,
  ],
  selector: 'app-employee-details',
  styleUrl: './employee-details.scss',
  templateUrl: './employee-details.html',
})
export class EmployeeDetailsPage {
  private readonly api = inject(EmployeeApiService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly snackBar = inject(MatSnackBar);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly id = this.route.snapshot.paramMap.get('id')!;
  protected readonly details = signal<EmployeeDetails | null>(null);
  protected readonly loading = signal(true);
  protected readonly error = signal('');
  protected readonly busy = signal(false);
  protected readonly status = new FormControl<EmployeeStatus>('Active', { nonNullable: true });
  protected readonly reason = new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(500)] });

  constructor() {
    this.load();
  }

  protected load(): void {
    this.loading.set(true);
    this.error.set('');
    this.api
      .get(this.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (details) => {
          this.details.set(details);
          this.status.setValue(details.employee.status);
          this.loading.set(false);
        },
        error: () => {
          this.error.set('Employee details could not be loaded.');
          this.loading.set(false);
        },
      });
  }

  protected saveStatus(): void {
    const employee = this.details()?.employee;
    if (!employee || this.status.value === employee.status || this.reason.invalid || this.busy()) {
      this.reason.markAsTouched();
      return;
    }

    this.busy.set(true);
    this.api
      .changeStatus(this.id, this.status.value, this.reason.value.trim())
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.busy.set(false);
          this.reason.reset('');
          this.snackBar.open('Employee status updated.', 'Close', { duration: 3000 });
          this.load();
        },
        error: (error: unknown) => {
          this.busy.set(false);
          this.snackBar.open(this.describeError(error), 'Close', { duration: 5000 });
        },
      });
  }

  protected upload(event: Event): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    if (!file) return;
    if (file.size > 10 * 1024 * 1024) {
      this.snackBar.open('Documents cannot exceed 10 MiB.', 'Close', { duration: 4000 });
      input.value = '';
      return;
    }

    this.busy.set(true);
    this.api
      .uploadDocument(this.id, file)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.busy.set(false);
          input.value = '';
          this.snackBar.open('Document uploaded securely.', 'Close', { duration: 3000 });
          this.load();
        },
        error: (error: unknown) => {
          this.busy.set(false);
          input.value = '';
          this.snackBar.open(this.describeError(error), 'Close', { duration: 5000 });
        },
      });
  }

  protected download(document: EmployeeDocument): void {
    this.api
      .downloadDocument(this.id, document.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (blob) => {
          const url = URL.createObjectURL(blob);
          const anchor = window.document.createElement('a');
          anchor.href = url;
          anchor.download = document.fileName;
          anchor.click();
          URL.revokeObjectURL(url);
        },
        error: () => this.snackBar.open('The document could not be downloaded.', 'Close', { duration: 4000 }),
      });
  }

  protected deleteDocument(document: EmployeeDocument): void {
    if (!window.confirm(`Delete “${document.fileName}”?`)) return;
    this.api
      .deleteDocument(this.id, document.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.snackBar.open('Document deleted.', 'Close', { duration: 3000 });
          this.load();
        },
        error: () => this.snackBar.open('The document could not be deleted.', 'Close', { duration: 4000 }),
      });
  }

  protected deleteEmployee(): void {
    const employee = this.details()?.employee;
    if (!employee || !window.confirm(`Remove ${employee.firstName} ${employee.lastName} from the active directory?`)) return;
    this.api
      .delete(this.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.snackBar.open('Employee removed from the directory.', 'Close', { duration: 3000 });
          void this.router.navigateByUrl('/employees');
        },
        error: () => this.snackBar.open('The employee could not be removed.', 'Close', { duration: 4000 }),
      });
  }

  protected humanStatus(status: EmployeeStatus): string {
    return status === 'OnLeave' ? 'On leave' : status;
  }

  private describeError(error: unknown): string {
    if (error instanceof HttpErrorResponse) {
      const errors = error.error?.errors as Record<string, string[]> | undefined;
      if (errors) return Object.values(errors).flat().join(' ');
      if (error.status === 413) return 'Documents cannot exceed 10 MiB.';
    }
    return 'The request could not be completed. Please try again.';
  }
}
