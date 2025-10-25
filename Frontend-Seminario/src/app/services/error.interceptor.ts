import { HttpInterceptorFn, HttpErrorResponse } from '@angular/common/http';
import { inject } from '@angular/core';
import { MatSnackBar } from '@angular/material/snack-bar';
import { AuthService } from './auth.service';
import { catchError, throwError } from 'rxjs';

export const errorInterceptor: HttpInterceptorFn = (req, next) => {
  const snack = inject(MatSnackBar);
  const auth = inject(AuthService);
  return next(req).pipe(
    catchError((err: HttpErrorResponse) => {
      if(err.status === 401){ auth.logout(); }
      const msg = err.error?.title || err.error || err.message || 'Error de red';
      snack.open(typeof msg === 'string' ? msg : 'Error', 'Cerrar', { duration: 3500 });
      return throwError(() => err);
    })
  );
};
