import { TestBed } from '@angular/core/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import {
  HttpClient,
  HttpContext,
  HttpErrorResponse,
  HttpEvent,
  HttpRequest,
  provideHttpClient,
  withInterceptors,
} from '@angular/common/http';
import { provideHttpClientTesting, HttpTestingController } from '@angular/common/http/testing';
import { Observable, Subscription, defer, throwError } from 'rxjs';
import { RETRY_ON_502, RETRY_502_DELAYS, retry502Interceptor } from './retry-502.interceptor';
import { RetryStatusService } from '../services/retry-status.service';

const URL = '/api/test';
const notice = (n: number, max: number) => `The AI is a bit busy right now… retrying (${n}/${max})`;
const optedIn = () => new HttpContext().set(RETRY_ON_502, true);

interface Outcome {
  value?: unknown;
  error?: unknown;
  completed: boolean;
}

describe('retry502Interceptor', () => {
  let http: HttpClient;
  let httpMock: HttpTestingController;
  let retryStatus: RetryStatusService;

  function configure(extraProviders: unknown[] = []): void {
    TestBed.configureTestingModule({
      providers: [
        provideZonelessChangeDetection(),
        provideHttpClient(withInterceptors([retry502Interceptor])),
        provideHttpClientTesting(),
        ...(extraProviders as never[]),
      ],
    });
    http = TestBed.inject(HttpClient);
    httpMock = TestBed.inject(HttpTestingController);
    retryStatus = TestBed.inject(RetryStatusService);
  }

  function send(context?: HttpContext): { outcome: Outcome; sub: Subscription } {
    const outcome: Outcome = { completed: false };
    const sub = http.get(URL, context ? { context } : {}).subscribe({
      next: v => (outcome.value = v),
      error: e => (outcome.error = e),
      complete: () => (outcome.completed = true),
    });
    return { outcome, sub };
  }

  function fail(status: number, statusText = 'Error'): void {
    httpMock.expectOne(URL).flush({ message: 'x' }, { status, statusText });
  }

  function failBadGateway(): void {
    fail(502, 'Bad Gateway');
  }

  beforeEach(() => {
    vi.useFakeTimers();
  });

  afterEach(() => {
    httpMock?.verify();
    vi.useRealTimers();
  });

  describe('RETRY_502_DELAYS token', () => {
    it('defaults to [3000, 5000, 7000, 10000]', () => {
      configure();
      expect(TestBed.inject(RETRY_502_DELAYS)).toEqual([3000, 5000, 7000, 10000]);
    });
  });

  describe('AC-6: pass-through without RETRY_ON_502', () => {
    beforeEach(() => configure());

    it('propagates a 502 after a single attempt and never sets a notice', () => {
      const setSpy = vi.spyOn(retryStatus, 'setRetrying');
      const clearSpy = vi.spyOn(retryStatus, 'clear');

      const { outcome } = send();
      failBadGateway();

      expect(outcome.error).toBeInstanceOf(HttpErrorResponse);
      expect((outcome.error as HttpErrorResponse).status).toBe(502);
      expect(retryStatus.retryNotice()).toBeNull();

      vi.advanceTimersByTime(30_000);
      httpMock.expectNone(URL);
      expect(retryStatus.retryNotice()).toBeNull();
      expect(setSpy).not.toHaveBeenCalled();
      expect(clearSpy).not.toHaveBeenCalled();
    });

    it('passes a successful response through untouched', () => {
      const { outcome } = send();
      httpMock.expectOne(URL).flush({ ok: true });

      expect(outcome.value).toEqual({ ok: true });
      expect(outcome.completed).toBe(true);
      expect(retryStatus.retryNotice()).toBeNull();
    });

    it('treats an explicit RETRY_ON_502=false context as pass-through', () => {
      const { outcome } = send(new HttpContext().set(RETRY_ON_502, false));
      failBadGateway();

      expect((outcome.error as HttpErrorResponse).status).toBe(502);
      vi.advanceTimersByTime(30_000);
      httpMock.expectNone(URL);
      expect(retryStatus.retryNotice()).toBeNull();
    });
  });

  describe('AC-7: opted-in 502 retries', () => {
    beforeEach(() => configure());

    it('retries at exactly 3000/5000/7000/10000 ms with n/4 notices, then propagates the final 502', () => {
      const { outcome } = send(optedIn());
      const delays = [3000, 5000, 7000, 10000];

      // Attempt 1
      failBadGateway();

      delays.forEach((delay, i) => {
        const attempt = i + 1;
        expect(retryStatus.retryNotice()).toBe(notice(attempt, 4));
        expect(outcome.error).toBeUndefined();

        vi.advanceTimersByTime(delay - 1);
        httpMock.expectNone(URL);

        vi.advanceTimersByTime(1);
        // Retry attempt (attempt + 1) fails with 502 again
        failBadGateway();
      });

      // 5 total attempts made; retries exhausted
      expect(outcome.error).toBeInstanceOf(HttpErrorResponse);
      expect((outcome.error as HttpErrorResponse).status).toBe(502);
      expect(retryStatus.retryNotice()).toBeNull();

      vi.advanceTimersByTime(60_000);
      httpMock.expectNone(URL);
    });

    it('clears the notice and emits the response on eventual success', () => {
      const { outcome } = send(optedIn());

      failBadGateway();
      expect(retryStatus.retryNotice()).toBe(notice(1, 4));
      vi.advanceTimersByTime(3000);

      failBadGateway();
      expect(retryStatus.retryNotice()).toBe(notice(2, 4));
      vi.advanceTimersByTime(5000);

      httpMock.expectOne(URL).flush({ ok: true });

      expect(outcome.value).toEqual({ ok: true });
      expect(outcome.completed).toBe(true);
      expect(outcome.error).toBeUndefined();
      expect(retryStatus.retryNotice()).toBeNull();
    });

    it('clears the notice on first-attempt success without ever setting it', () => {
      const setSpy = vi.spyOn(retryStatus, 'setRetrying');
      const { outcome } = send(optedIn());
      httpMock.expectOne(URL).flush({ ok: true });

      expect(outcome.value).toEqual({ ok: true });
      expect(setSpy).not.toHaveBeenCalled();
      expect(retryStatus.retryNotice()).toBeNull();
    });

    it('clears the notice and stops retrying when the caller unsubscribes mid-delay', () => {
      const { outcome, sub } = send(optedIn());

      failBadGateway();
      expect(retryStatus.retryNotice()).toBe(notice(1, 4));

      vi.advanceTimersByTime(1500);
      sub.unsubscribe();

      expect(retryStatus.retryNotice()).toBeNull();
      vi.advanceTimersByTime(60_000);
      httpMock.expectNone(URL);
      expect(outcome.error).toBeUndefined();
      expect(outcome.value).toBeUndefined();
    });
  });

  describe('AC-7: overridden RETRY_502_DELAYS', () => {
    beforeEach(() => configure([{ provide: RETRY_502_DELAYS, useValue: [100, 200] }]));

    it('honors the overridden delays and retry count', () => {
      const { outcome } = send(optedIn());

      failBadGateway();
      expect(retryStatus.retryNotice()).toBe(notice(1, 2));
      vi.advanceTimersByTime(99);
      httpMock.expectNone(URL);
      vi.advanceTimersByTime(1);

      failBadGateway();
      expect(retryStatus.retryNotice()).toBe(notice(2, 2));
      vi.advanceTimersByTime(199);
      httpMock.expectNone(URL);
      vi.advanceTimersByTime(1);

      failBadGateway();

      expect((outcome.error as HttpErrorResponse).status).toBe(502);
      expect(retryStatus.retryNotice()).toBeNull();
      vi.advanceTimersByTime(60_000);
      httpMock.expectNone(URL);
    });
  });

  describe('AC-8: non-retryable errors fail fast', () => {
    beforeEach(() => configure());

    for (const status of [400, 404, 429, 500, 503]) {
      it(`propagates an opted-in ${status} immediately with zero retries`, () => {
        const setSpy = vi.spyOn(retryStatus, 'setRetrying');
        const { outcome } = send(optedIn());
        fail(status);

        expect(outcome.error).toBeInstanceOf(HttpErrorResponse);
        expect((outcome.error as HttpErrorResponse).status).toBe(status);
        expect(retryStatus.retryNotice()).toBeNull();
        expect(setSpy).not.toHaveBeenCalled();

        vi.advanceTimersByTime(60_000);
        httpMock.expectNone(URL);
      });
    }

    it('propagates an opted-in status-0 network error immediately with zero retries', () => {
      const setSpy = vi.spyOn(retryStatus, 'setRetrying');
      const { outcome } = send(optedIn());
      httpMock.expectOne(URL).error(new ProgressEvent('error'), { status: 0, statusText: 'Unknown Error' });

      expect(outcome.error).toBeInstanceOf(HttpErrorResponse);
      expect((outcome.error as HttpErrorResponse).status).toBe(0);
      expect(retryStatus.retryNotice()).toBeNull();
      expect(setSpy).not.toHaveBeenCalled();

      vi.advanceTimersByTime(60_000);
      httpMock.expectNone(URL);
    });

    it('propagates a non-HttpErrorResponse error from downstream immediately with zero retries', () => {
      const setSpy = vi.spyOn(retryStatus, 'setRetrying');
      const boom = new Error('x');
      let subscriptions = 0;
      const next = vi.fn(
        (_req: HttpRequest<unknown>): Observable<HttpEvent<unknown>> =>
          defer(() => {
            subscriptions++;
            return throwError(() => boom);
          }),
      );
      const req = new HttpRequest('GET', URL, { context: optedIn() });

      let error: unknown;
      const result$: Observable<HttpEvent<unknown>> = TestBed.runInInjectionContext(() =>
        retry502Interceptor(req, next),
      );
      result$.subscribe({
        error: (e: unknown) => (error = e),
      });

      expect(error).toBe(boom);
      vi.advanceTimersByTime(60_000);
      expect(subscriptions).toBe(1);
      expect(next).toHaveBeenCalledTimes(1);
      expect(retryStatus.retryNotice()).toBeNull();
      expect(setSpy).not.toHaveBeenCalled();
    });
  });
});
