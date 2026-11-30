import { DatePipe } from '@angular/common';
import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { catchError, debounceTime, distinctUntilChanged, finalize, of, startWith, Subject, switchMap } from 'rxjs';
import { EmployeeApiService } from '../core/employees/employee-api.service';
import { EmployeeDto, EmployeePage, EmployeeStatus } from '../core/employees/employee.models';

@Component({
  imports: [DatePipe, MatButtonModule, MatFormFieldModule, MatInputModule, MatSelectModule, ReactiveFormsModule, RouterLink],
  selector: 'app-employee-list',
  styleUrl: './employee-list.scss',
  templateUrl: './employee-list.html',
})
export class EmployeeListPage {
  private readonly api = inject(EmployeeApiService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly reload = new Subject<void>();
  protected readonly Math = Math;
  protected readonly search = new FormControl('', { nonNullable: true });
  protected readonly status = new FormControl<EmployeeStatus | ''>('', { nonNullable: true });
  protected readonly items = signal<EmployeeDto[]>([]);
  protected readonly loading = signal(true);
  protected readonly error = signal('');
  protected readonly page = signal(1);
  protected readonly pageSize = 25;
  protected readonly totalCount = signal(0);

  constructor() {
    this.reload
      .pipe(
        startWith(void 0),
        switchMap(() => {
          this.loading.set(true);
          this.error.set('');
          return this.api
            .list({
              search: this.search.value.trim(),
              status: this.status.value,
              page: this.page(),
              pageSize: this.pageSize,
            })
            .pipe(
              catchError(() => {
                this.error.set('Employee records could not be loaded. Please try again.');
                return of(null);
              }),
              finalize(() => this.loading.set(false)),
            );
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((result: EmployeePage | null) => {
        if (!result) return;
        this.items.set(result.items);
        this.totalCount.set(result.totalCount);
      });

    this.search.valueChanges
      .pipe(debounceTime(300), distinctUntilChanged(), takeUntilDestroyed(this.destroyRef))
      .subscribe(() => {
        this.page.set(1);
        this.reload.next();
      });
    this.status.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => {
      this.page.set(1);
      this.reload.next();
    });
  }

  protected goToPage(page: number): void {
    const lastPage = Math.max(1, Math.ceil(this.totalCount() / this.pageSize));
    if (page < 1 || page > lastPage) return;
    this.page.set(page);
    this.reload.next();
  }

  protected retry(): void {
    this.reload.next();
  }

  protected fullName(employee: EmployeeDto): string {
    return `${employee.firstName} ${employee.lastName}`;
  }
}
