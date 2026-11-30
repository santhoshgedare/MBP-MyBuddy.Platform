import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Injectable, signal } from '@angular/core';
import { Observable, catchError, finalize, map, of, shareReplay, tap, throwError } from 'rxjs';
import { environment } from '../../../environments/environment';
import { AuthTokens, LoginRequest, RegisterTenantRequest } from './auth.models';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly accessTokenState = signal<string | null>(null);
  private restoration?: Observable<boolean>;
  readonly isAuthenticated = signal(false);
  readonly role = signal<AuthTokens['role'] | null>(null);

  constructor(private readonly http: HttpClient) {}

  get accessToken(): string | null {
    return this.accessTokenState();
  }

  register(request: RegisterTenantRequest): Observable<AuthTokens> {
    return this.http
      .post<AuthTokens>(`${environment.apiBaseUrl}/auth/register-tenant`, request, { withCredentials: true })
      .pipe(tap((tokens) => this.setTokens(tokens)));
  }

  login(request: LoginRequest): Observable<AuthTokens> {
    return this.http
      .post<AuthTokens>(`${environment.apiBaseUrl}/auth/login`, request, { withCredentials: true })
      .pipe(tap((tokens) => this.setTokens(tokens)));
  }

  restoreSession(): Observable<boolean> {
    return this.refreshSession(false);
  }

  refreshSession(force: boolean): Observable<boolean> {
    if (this.accessTokenState() && !force) return of(true);
    if (this.restoration) return this.restoration;

    this.restoration = this.http
      .post<AuthTokens>(`${environment.apiBaseUrl}/auth/refresh`, null, { withCredentials: true })
      .pipe(
        tap((tokens) => this.setTokens(tokens)),
        map(() => true),
        catchError((error: unknown) => {
          if (error instanceof HttpErrorResponse && (error.status === 401 || error.status === 400)) {
            this.clearTokens();
            return of(false);
          }
          return throwError(() => error);
        }),
        finalize(() => (this.restoration = undefined)),
        shareReplay({ bufferSize: 1, refCount: false }),
      );
    return this.restoration;
  }

  logout(): Observable<void> {
    if (!this.accessTokenState()) {
      this.clearTokens();
      return of(void 0);
    }

    return this.http
      .post<void>(`${environment.apiBaseUrl}/auth/logout`, null, { withCredentials: true })
      .pipe(tap(() => this.clearTokens()));
  }

  private setTokens(tokens: AuthTokens): void {
    this.accessTokenState.set(tokens.accessToken);
    this.isAuthenticated.set(true);
    this.role.set(tokens.role);
  }

  private clearTokens(): void {
    this.accessTokenState.set(null);
    this.isAuthenticated.set(false);
    this.role.set(null);
  }
}
