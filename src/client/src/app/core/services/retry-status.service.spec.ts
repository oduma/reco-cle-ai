import { TestBed } from '@angular/core/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { RetryStatusService } from './retry-status.service';

describe('RetryStatusService', () => {
  let service: RetryStatusService;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideZonelessChangeDetection()],
    });
    service = TestBed.inject(RetryStatusService);
  });

  it('is provided in root and starts with a null retry notice', () => {
    expect(service).toBeTruthy();
    expect(service.retryNotice()).toBeNull();
  });

  it('setRetrying produces the exact busy notice with a U+2026 ellipsis', () => {
    service.setRetrying(1, 4);
    expect(service.retryNotice()).toBe('The AI is a bit busy right now… retrying (1/4)');
  });

  it('setRetrying reflects the given attempt and max attempts', () => {
    service.setRetrying(3, 7);
    expect(service.retryNotice()).toBe('The AI is a bit busy right now… retrying (3/7)');
  });

  it('clear resets the notice to null', () => {
    service.setRetrying(2, 4);
    service.clear();
    expect(service.retryNotice()).toBeNull();
  });

  it('clear is safe when the notice is already null', () => {
    service.clear();
    expect(service.retryNotice()).toBeNull();
  });
});
