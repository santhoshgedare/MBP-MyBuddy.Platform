import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  EmployeeDetails,
  EmployeeDocument,
  EmployeeDto,
  EmployeeInput,
  EmployeePage,
  EmployeeStatus,
} from './employee.models';

@Injectable({ providedIn: 'root' })
export class EmployeeApiService {
  private readonly url = `${environment.apiBaseUrl}/employees`;

  constructor(private readonly http: HttpClient) {}

  list(filters: {
    search?: string;
    status?: EmployeeStatus | '';
    department?: string;
    page: number;
    pageSize: number;
  }): Observable<EmployeePage> {
    let params = new HttpParams().set('page', filters.page).set('pageSize', filters.pageSize);
    if (filters.search) params = params.set('search', filters.search);
    if (filters.status) params = params.set('status', filters.status);
    if (filters.department) params = params.set('department', filters.department);
    return this.http.get<EmployeePage>(this.url, { params });
  }

  get(id: string): Observable<EmployeeDetails> {
    return this.http.get<EmployeeDetails>(`${this.url}/${id}`);
  }

  create(employee: EmployeeInput): Observable<EmployeeDto> {
    return this.http.post<EmployeeDto>(this.url, employee);
  }

  update(id: string, employee: EmployeeInput): Observable<EmployeeDto> {
    return this.http.put<EmployeeDto>(`${this.url}/${id}`, employee);
  }

  changeStatus(id: string, status: EmployeeStatus, reason: string): Observable<EmployeeDto> {
    return this.http.put<EmployeeDto>(`${this.url}/${id}/status`, { status, reason });
  }

  delete(id: string): Observable<void> {
    return this.http.delete<void>(`${this.url}/${id}`);
  }

  uploadDocument(employeeId: string, file: File): Observable<EmployeeDocument> {
    const body = new FormData();
    body.append('file', file, file.name);
    return this.http.post<EmployeeDocument>(`${this.url}/${employeeId}/documents`, body);
  }

  downloadDocument(employeeId: string, documentId: string): Observable<Blob> {
    return this.http.get(`${this.url}/${employeeId}/documents/${documentId}`, { responseType: 'blob' });
  }

  deleteDocument(employeeId: string, documentId: string): Observable<void> {
    return this.http.delete<void>(`${this.url}/${employeeId}/documents/${documentId}`);
  }
}
