import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting, HttpTestingController } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { AuthService } from './auth.service';
import { AuthTokens } from './auth.models';

describe('AuthService', () => {
  let service: AuthService;
  let http: HttpTestingController;

  const tokens: AuthTokens = {
    accessToken: 'access-token',
    accessTokenExpiresAtUtc: '2026-11-30T12:15:00Z',
    refreshTokenExpiresAtUtc: '2026-12-30T12:00:00Z',
    tenantId: 'tenant-id',
    tenantSlug: 'example',
    role: 'Administrator',
  };

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(AuthService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('keeps the access token in memory and restores it through the HttpOnly refresh cookie', () => {
    service.login({ tenantSlug: 'example', email: 'admin@example.test', password: 'a-strong-password' }).subscribe();
    const login = http.expectOne('/api/auth/login');
    expect(login.request.withCredentials).toBe(true);
    login.flush(tokens);

    expect(service.accessToken).toBe('access-token');
    expect(service.isAuthenticated()).toBe(true);
    expect(localStorage.getItem('accessToken')).toBeNull();
  });

  it('rotates an expired access token using the refresh cookie', () => {
    service.login({ tenantSlug: 'example', email: 'admin@example.test', password: 'a-strong-password' }).subscribe();
    http.expectOne('/api/auth/login').flush(tokens);

    let restored = false;
    service.refreshSession(true).subscribe((authenticated) => (restored = authenticated));
    const refresh = http.expectOne('/api/auth/refresh');
    expect(refresh.request.withCredentials).toBe(true);
    refresh.flush({ ...tokens, accessToken: 'renewed-access-token' });

    expect(restored).toBe(true);
    expect(service.accessToken).toBe('renewed-access-token');
  });
});
