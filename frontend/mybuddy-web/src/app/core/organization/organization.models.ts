import { TenantRole } from '../auth/auth.models';

export interface Organization {
  id: string;
  name: string;
  slug: string;
  isActive: boolean;
  createdAtUtc: string;
  updatedAtUtc: string | null;
}

export interface OrganizationMember {
  membershipId: string;
  userId: string;
  email: string;
  firstName: string;
  lastName: string;
  role: TenantRole;
  isActive: boolean;
  createdAtUtc: string;
  updatedAtUtc: string | null;
}
