import { Injectable, signal } from '@angular/core';

/** App-wide state for the in-bubble "retrying" notice shown during transient 502 retries. */
@Injectable({ providedIn: 'root' })
export class RetryStatusService {
  private readonly _notice = signal<string | null>(null);

  readonly retryNotice = this._notice.asReadonly();

  setRetrying(attempt: number, maxAttempts: number): void {
    this._notice.set(`The AI is a bit busy right now… retrying (${attempt}/${maxAttempts})`);
  }

  clear(): void {
    this._notice.set(null);
  }
}
