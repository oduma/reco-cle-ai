import { TestBed } from '@angular/core/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting, HttpTestingController, TestRequest } from '@angular/common/http/testing';
import { GeoWeatherService } from './geo-weather.service';

const CONTEXT_URL = '/api/environment/context';

describe('GeoWeatherService', () => {
  let service: GeoWeatherService;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideZonelessChangeDetection(),
        provideHttpClient(),
        provideHttpClientTesting(),
      ],
    });
    service  = TestBed.inject(GeoWeatherService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpMock.verify());

  function expectContextRequest(): TestRequest {
    const req = httpMock.expectOne(CONTEXT_URL);
    expect(req.request.method).toBe('GET');
    return req;
  }

  function expectAllNull(): void {
    expect(service.locationLabel()).toBeNull();
    expect(service.locationContext()).toBeNull();
    expect(service.weatherContext()).toBeNull();
  }

  it('issues exactly one GET /api/environment/context on construction', async () => {
    const req = expectContextRequest();
    expect(req.request.body).toBeNull();
    req.flush({ locationLabel: null, locationContext: null, weatherContext: null });
    await Promise.resolve();
  });

  it('starts with all three signals null before the response arrives', async () => {
    expectAllNull();
    expectContextRequest().flush({ locationLabel: null, locationContext: null, weatherContext: null });
  });

  it('populates all three signals from a full response', async () => {
    expectContextRequest().flush({
      locationLabel: 'London, United Kingdom',
      locationContext: 'The user is in London, United Kingdom.',
      weatherContext: 'Current weather: light rain, 12°C.',
    });
    await Promise.resolve();

    expect(service.locationLabel()).toBe('London, United Kingdom');
    expect(service.locationContext()).toBe('The user is in London, United Kingdom.');
    expect(service.weatherContext()).toBe('Current weather: light rain, 12°C.');
  });

  it('handles a partial response with weather null', async () => {
    expectContextRequest().flush({
      locationLabel: 'Paris, France',
      locationContext: 'The user is in Paris, France.',
      weatherContext: null,
    });
    await Promise.resolve();

    expect(service.locationLabel()).toBe('Paris, France');
    expect(service.locationContext()).toBe('The user is in Paris, France.');
    expect(service.weatherContext()).toBeNull();
  });

  it('handles a partial response with location null', async () => {
    expectContextRequest().flush({
      locationLabel: null,
      locationContext: null,
      weatherContext: 'Current weather: clear sky, 25°C.',
    });
    await Promise.resolve();

    expect(service.locationLabel()).toBeNull();
    expect(service.locationContext()).toBeNull();
    expect(service.weatherContext()).toBe('Current weather: clear sky, 25°C.');
  });

  it('leaves all signals null for an all-null response', async () => {
    expectContextRequest().flush({ locationLabel: null, locationContext: null, weatherContext: null });
    await Promise.resolve();

    expectAllNull();
  });

  it('coerces missing properties ({} response) to null', async () => {
    expectContextRequest().flush({});
    await Promise.resolve();

    expectAllNull();
  });

  it('leaves all signals null and does not throw on HTTP 500', async () => {
    const req = expectContextRequest();
    expect(() =>
      req.flush('boom', { status: 500, statusText: 'Internal Server Error' }),
    ).not.toThrow();
    await Promise.resolve();

    expectAllNull();
  });

  it('leaves all signals null and does not throw on a network error', async () => {
    const req = expectContextRequest();
    expect(() => req.error(new ProgressEvent('error'))).not.toThrow();
    await Promise.resolve();

    expectAllNull();
  });
});
