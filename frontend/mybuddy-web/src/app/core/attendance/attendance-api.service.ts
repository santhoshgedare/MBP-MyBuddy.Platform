import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { AttendancePage, AttendanceStatus, CreateAttendanceInput, AttendanceInput } from './attendance.models';

@Injectable({ providedIn: 'root' })
export class AttendanceApiService {
  private readonly url = `${environment.apiBaseUrl}/attendance`;

  constructor(private readonly http: HttpClient) {}

  list(filters: {
    fromDate: string;
    toDate: string;
    employeeId?: string;
    status?: AttendanceStatus | '';
    page: number;
    pageSize: number;
  }): Observable<AttendancePage> {
    let params = new HttpParams()
      .set('fromDate', filters.fromDate)
      .set('toDate', filters.toDate)
      .set('page', filters.page)
      .set('pageSize', filters.pageSize);
    if (filters.employeeId) params = params.set('employeeId', filters.employeeId);
    if (filters.status) params = params.set('status', filters.status);
    return this.http.get<AttendancePage>(this.url, { params });
  }

  create(record: CreateAttendanceInput): Observable<AttendancePage['items'][number]> {
    return this.http.post<AttendancePage['items'][number]>(this.url, record);
  }

  update(id: string, record: AttendanceInput): Observable<AttendancePage['items'][number]> {
    return this.http.put<AttendancePage['items'][number]>(`${this.url}/${id}`, record);
  }
}
