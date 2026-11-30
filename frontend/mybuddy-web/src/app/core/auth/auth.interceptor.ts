import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, switchMap, throwError } from 'rxjs';
import { environment } from '../../../environments/environment';
import { AuthService } from './auth.service';

export const authInterceptor: HttpInterceptorFn = (request, next) => {
  const auth = inject(AuthService);
  const token = auth.accessToken;
  if (!token || !request.url.startsWith(environment.apiBaseUrl)) return next(request);

  return next(request.clone({ setHeaders: { Authorization: `Bearer ${token}` } })).pipe(
    catchError((error: unknown) => {
      if (
        !(error instanceof Error && 'status' in error && error.status === 401) ||
        request.url.includes('/auth/')
      ) {
        return throwError(() => error);
      }

      return auth.refreshSession(true).pipe(
        switchMap((authenticated) => {
          const renewedToken = auth.accessToken;
          if (!authenticated || !renewedToken) return throwError(() => error);
          return next(request.clone({ setHeaders: { Authorization: `Bearer ${renewedToken}` } }));
        }),
      );
    }),
  );
};
