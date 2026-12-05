import {
  HttpErrorResponse,
  HttpInterceptorFn,
} from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';

import { AuthSessionStore } from '../auth/auth-session.store';
import { NotificationService } from '../feedback/notification.service';

export const httpErrorInterceptor: HttpInterceptorFn = (request, next) => {
  const notificationService = inject(NotificationService);
  const session = inject(AuthSessionStore);
  const router = inject(Router);

  return next(request).pipe(
    catchError((error: HttpErrorResponse) => {
      const isLogin = request.url.endsWith('/auth/login');
      const isSessionCheck = request.url.endsWith('/auth/me');

      if (error.status === 401 && !isLogin && !isSessionCheck) {
        session.clear();
        notificationService.show(
          'Tu sesión terminó. Inicia sesión nuevamente para continuar.',
          'info',
        );

        void router.navigate(['/login'], {
          queryParams: { returnUrl: router.url },
        });
      } else if (error.status === 403) {
        notificationService.show(
          'No tienes permiso para realizar esta operación.',
          'error',
        );
      } else if (error.status === 0) {
        notificationService.show(
          'No hay conexión con LensFlow API. Revisa que el backend esté activo.',
          'error',
        );
      }

      return throwError(() => error);
    }),
  );
};
