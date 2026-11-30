import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { TenantRole } from '../auth/auth.models';
import { Organization, OrganizationMember } from './organization.models';

@Injectable({ providedIn: 'root' })
export class OrganizationApiService {
  private readonly url = `${environment.apiBaseUrl}/organization/current`;

  constructor(private readonly http: HttpClient) {}

  get(): Observable<Organization> {
    return this.http.get<Organization>(this.url);
  }

  update(name: string): Observable<Organization> {
    return this.http.put<Organization>(this.url, { name });
  }

  listMembers(): Observable<OrganizationMember[]> {
    return this.http.get<OrganizationMember[]>(`${this.url}/members`);
  }

  addMember(email: string, role: TenantRole): Observable<OrganizationMember> {
    return this.http.post<OrganizationMember>(`${this.url}/members`, { email, role });
  }

  updateRole(membershipId: string, role: TenantRole): Observable<OrganizationMember> {
    return this.http.put<OrganizationMember>(`${this.url}/members/${membershipId}/role`, { role });
  }

  deactivate(membershipId: string): Observable<void> {
    return this.http.delete<void>(`${this.url}/members/${membershipId}`);
  }
}
