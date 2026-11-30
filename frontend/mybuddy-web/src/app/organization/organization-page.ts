import { HttpErrorResponse } from '@angular/common/http';
import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatSnackBar, MatSnackBarModule } from '@angular/material/snack-bar';
import { TenantRole } from '../core/auth/auth.models';
import { AuthService } from '../core/auth/auth.service';
import { OrganizationApiService } from '../core/organization/organization-api.service';
import { Organization, OrganizationMember } from '../core/organization/organization.models';

@Component({
  imports: [
    MatButtonModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    MatSnackBarModule,
    ReactiveFormsModule,
  ],
  selector: 'app-organization-page',
  styleUrl: './organization-page.scss',
  templateUrl: './organization-page.html',
})
export class OrganizationPage {
  private readonly formBuilder = inject(FormBuilder);
  private readonly api = inject(OrganizationApiService);
  private readonly auth = inject(AuthService);
  private readonly snackBar = inject(MatSnackBar);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly organization = signal<Organization | null>(null);
  protected readonly members = signal<OrganizationMember[]>([]);
  protected readonly loading = signal(true);
  protected readonly savingOrganization = signal(false);
  protected readonly addingMember = signal(false);
  protected readonly error = signal('');
  protected readonly canManage = computed(() => this.auth.role() === 'Administrator');

  protected readonly organizationForm = this.formBuilder.nonNullable.group({
    name: ['', [Validators.required, Validators.maxLength(200)]],
  });
  protected readonly memberForm = this.formBuilder.nonNullable.group({
    email: ['', [Validators.required, Validators.email, Validators.maxLength(256)]],
    role: ['Employee' as TenantRole, [Validators.required]],
  });

  constructor() {
    this.load();
  }

  protected load(): void {
    this.loading.set(true);
    this.error.set('');
    this.api
      .get()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (organization) => {
          this.organization.set(organization);
          this.organizationForm.patchValue({ name: organization.name });
          this.loading.set(false);
        },
        error: (error: unknown) => {
          this.loading.set(false);
          this.error.set(this.describeError(error));
        },
      });

    this.api
      .listMembers()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (members) => this.members.set(members),
        error: (error: unknown) => this.error.set(this.describeError(error)),
      });
  }

  protected saveOrganization(): void {
    if (this.organizationForm.invalid || this.savingOrganization()) {
      this.organizationForm.markAllAsTouched();
      return;
    }

    this.savingOrganization.set(true);
    this.api
      .update(this.organizationForm.controls.name.value.trim())
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (organization) => {
          this.organization.set(organization);
          this.savingOrganization.set(false);
          this.snackBar.open('Company profile updated.', 'Close', { duration: 3000 });
        },
        error: (error: unknown) => {
          this.savingOrganization.set(false);
          this.snackBar.open(this.describeError(error), 'Close', { duration: 5000 });
        },
      });
  }

  protected addMember(): void {
    if (this.memberForm.invalid || this.addingMember()) {
      this.memberForm.markAllAsTouched();
      return;
    }

    const { email, role } = this.memberForm.getRawValue();
    this.addingMember.set(true);
    this.api
      .addMember(email.trim(), role)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (member) => {
          this.addingMember.set(false);
          this.memberForm.reset({ email: '', role: 'Employee' });
          this.members.update((members) => {
            const existing = members.findIndex((item) => item.membershipId === member.membershipId);
            return existing < 0
              ? [...members, member].sort((a, b) => a.lastName.localeCompare(b.lastName))
              : members.map((item) => item.membershipId === member.membershipId ? member : item);
          });
          this.snackBar.open('Member added to the company.', 'Close', { duration: 3000 });
        },
        error: (error: unknown) => {
          this.addingMember.set(false);
          this.snackBar.open(this.describeError(error), 'Close', { duration: 5000 });
        },
      });
  }

  protected changeRole(member: OrganizationMember, role: TenantRole): void {
    if (member.role === role) return;
    this.api
      .updateRole(member.membershipId, role)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (updated) => {
          this.members.update((members) =>
            members.map((item) => item.membershipId === updated.membershipId ? updated : item),
          );
          this.snackBar.open('Member role updated.', 'Close', { duration: 3000 });
        },
        error: (error: unknown) => {
          this.snackBar.open(this.describeError(error), 'Close', { duration: 5000 });
          this.load();
        },
      });
  }

  protected deactivate(member: OrganizationMember): void {
    if (!window.confirm(`Remove ${member.firstName} ${member.lastName} from this company?`)) return;
    this.api
      .deactivate(member.membershipId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.members.update((members) =>
            members.map((item) =>
              item.membershipId === member.membershipId ? { ...item, isActive: false } : item,
            ),
          );
          this.snackBar.open('Member access deactivated.', 'Close', { duration: 3000 });
        },
        error: (error: unknown) => {
          this.snackBar.open(this.describeError(error), 'Close', { duration: 5000 });
          this.load();
        },
      });
  }

  protected humanRole(role: TenantRole): string {
    return role;
  }

  protected activeMemberCount(): number {
    return this.members().filter((member) => member.isActive).length;
  }

  private describeError(error: unknown): string {
    if (error instanceof HttpErrorResponse) {
      const errors = error.error?.errors as Record<string, string[]> | undefined;
      if (errors) return Object.values(errors).flat().join(' ');
      if (error.status === 401 || error.status === 403)
        return 'You do not have permission to manage this company.';
    }
    return 'Company information could not be loaded. Please try again.';
  }
}
