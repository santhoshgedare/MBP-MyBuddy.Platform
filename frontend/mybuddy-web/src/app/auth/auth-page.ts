import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { AuthService } from '../core/auth/auth.service';

@Component({
  imports: [MatButtonModule, MatFormFieldModule, MatInputModule, ReactiveFormsModule, RouterLink],
  selector: 'app-auth-page',
  styleUrl: './auth-page.scss',
  templateUrl: './auth-page.html',
})
export class AuthPage {
  private readonly formBuilder = inject(FormBuilder);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  protected readonly isRegister = this.route.snapshot.routeConfig?.path === 'register';
  protected readonly loading = signal(false);
  protected readonly errorMessage = signal(
    this.route.snapshot.queryParamMap.has('unavailable')
      ? 'The service is temporarily unavailable. Check your connection and try again.'
      : '',
  );
  protected readonly form = this.formBuilder.nonNullable.group({
    companyName: ['', [Validators.required, Validators.maxLength(200)]],
    tenantSlug: ['', [Validators.required, Validators.maxLength(64), Validators.pattern(/^[a-zA-Z0-9]+(?:-[a-zA-Z0-9]+)*$/)]],
    firstName: ['', [Validators.required, Validators.maxLength(100)]],
    lastName: ['', [Validators.required, Validators.maxLength(100)]],
    email: ['', [Validators.required, Validators.email, Validators.maxLength(256)]],
    password: ['', [Validators.required, Validators.minLength(12), Validators.maxLength(256)]],
  });

  constructor() {
    if (!this.isRegister) {
      this.form.controls.companyName.disable();
      this.form.controls.firstName.disable();
      this.form.controls.lastName.disable();
    }
  }

  protected submit(): void {
    if (this.form.invalid || this.loading()) {
      this.form.markAllAsTouched();
      return;
    }

    this.loading.set(true);
    this.errorMessage.set('');
    const value = this.form.getRawValue();
    const request = this.isRegister
      ? this.auth.register({
          companyName: value.companyName.trim(),
          tenantSlug: value.tenantSlug.trim().toLowerCase(),
          firstName: value.firstName.trim(),
          lastName: value.lastName.trim(),
          email: value.email.trim(),
          password: value.password,
        })
      : this.auth.login({
          tenantSlug: value.tenantSlug.trim().toLowerCase(),
          email: value.email.trim(),
          password: value.password,
        });

    request.subscribe({
      next: () => {
        this.loading.set(false);
        void this.router.navigateByUrl('/employees');
      },
      error: (error: unknown) => {
        this.loading.set(false);
        this.errorMessage.set(this.describeError(error));
      },
    });
  }

  private describeError(error: unknown): string {
    if (error instanceof HttpErrorResponse) {
      if (error.status === 401) return 'The company URL, email or password is incorrect.';
      if (error.status === 429) return 'Too many attempts. Wait a minute and try again.';
      const validationErrors = error.error?.errors as Record<string, string[]> | undefined;
      if (validationErrors) return Object.values(validationErrors).flat().join(' ');
      if (error.status === 0 || error.status >= 500) return 'MyBuddy could not reach the service. Check the API and try again.';
    }
    return 'We could not complete sign-in. Please check your details and try again.';
  }
}
