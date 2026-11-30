export interface AuthTokens {
  accessToken: string;
  accessTokenExpiresAtUtc: string;
  refreshTokenExpiresAtUtc: string;
  tenantId: string;
  tenantSlug: string;
  role: TenantRole;
}

export type TenantRole = 'Administrator' | 'Manager' | 'Employee';

export interface RegisterTenantRequest {
  companyName: string;
  tenantSlug: string;
  email: string;
  password: string;
  firstName: string;
  lastName: string;
}

export interface LoginRequest {
  tenantSlug: string;
  email: string;
  password: string;
}
