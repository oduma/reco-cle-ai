import { InjectionToken, inject } from '@angular/core';
import { HttpContextToken, HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { finalize, retry, throwError, timer } from 'rxjs';
import { RetryStatusService } from '../services/retry-status.service';

/** Opt-in flag: only requests carrying `RETRY_ON_502 = true` are retried on 502. */
export const RETRY_ON_502 = new HttpContextToken<boolean>(() => false);

/** Delay (ms) before each retry attempt; its length is the maximum number of retries. */
export const RETRY_502_DELAYS = new InjectionToken<readonly number[]>('RETRY_502_DELAYS', {
  providedIn: 'root',
  factory: () => [3000, 5000, 7000, 10000],
});

/** Transparently retries opted-in requests on 502 Bad Gateway, publishing progress via RetryStatusService. */
export const retry502Interceptor: HttpInterceptorFn = (req, next) => {
  if (!req.context.get(RETRY_ON_502)) {
    return next(req);
  }

  const delays = inject(RETRY_502_DELAYS);
  const retryStatus = inject(RetryStatusService);

  return next(req).pipe(
    retry({
      count: delays.length,
      delay: (err: unknown, retryCount: number) => {
        if (!(err instanceof HttpErrorResponse) || err.status !== 502) {
          return throwError(() => err);
        }
        retryStatus.setRetrying(retryCount, delays.length);
        return timer(delays[retryCount - 1]);
      },
    }),
    finalize(() => retryStatus.clear()),
  );
};
