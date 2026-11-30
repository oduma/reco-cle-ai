import { TestBed } from '@angular/core/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting, HttpTestingController } from '@angular/common/http/testing';
import { RecommendationService, RecommendationResponse } from './recommendation.service';
import { RETRY_ON_502 } from '../interceptors/retry-502.interceptor';

const EMPTY_RESPONSE: RecommendationResponse = {
  narrative: '',
  suggestions: [],
  message: null,
  providerUsed: 'gemini',
  usedFallback: false,
  aiReplyEventId: 0,
};

describe('RecommendationService', () => {
  let service: RecommendationService;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideZonelessChangeDetection(),
        provideHttpClient(),
        provideHttpClientTesting(),
        RecommendationService,
      ],
    });
    service = TestBed.inject(RecommendationService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpMock.verify());

  describe('request shape', () => {
    it('POSTs to /api/recommendations', () => {
      service.getRecommendations('melancholic jazz').subscribe();

      const req = httpMock.expectOne('/api/recommendations');
      expect(req.request.method).toBe('POST');
      expect(req.request.url).toBe('/api/recommendations');
      req.flush(EMPTY_RESPONSE);
    });

    it('opts the request into 502 retry via the RETRY_ON_502 context token', () => {
      service.getRecommendations('melancholic jazz').subscribe();

      const req = httpMock.expectOne('/api/recommendations');
      expect(req.request.context.get(RETRY_ON_502)).toBe(true);
      req.flush(EMPTY_RESPONSE);
    });

    it('sets RETRY_ON_502 even when every optional parameter is supplied', () => {
      service
        .getRecommendations('jazz', 'inner-shout', 'noir', 'Paris, France', 'Rain', 'Default')
        .subscribe();

      const req = httpMock.expectOne('/api/recommendations');
      expect(req.request.context.get(RETRY_ON_502)).toBe(true);
      req.flush(EMPTY_RESPONSE);
    });
  });

  describe('request body (snapshot of the pre-change payload)', () => {
    it('applies defaults and nulls when only the prompt is supplied', () => {
      service.getRecommendations('melancholic jazz').subscribe();

      const req = httpMock.expectOne('/api/recommendations');
      expect(req.request.body).toEqual({
        prompt: 'melancholic jazz',
        provider: 'gemini',
        mood: 'normal',
        locationContext: null,
        weatherContext: null,
        promptSetName: null,
      });
      expect(Object.keys(req.request.body)).toEqual([
        'prompt',
        'provider',
        'mood',
        'locationContext',
        'weatherContext',
        'promptSetName',
      ]);
      req.flush(EMPTY_RESPONSE);
    });

    it('passes every optional parameter through verbatim when all are supplied', () => {
      service
        .getRecommendations('jazz', 'inner-whisper', 'poetic', 'Oslo, Norway', 'Light snow', 'Late Night')
        .subscribe();

      const req = httpMock.expectOne('/api/recommendations');
      expect(req.request.body).toEqual({
        prompt: 'jazz',
        provider: 'inner-whisper',
        mood: 'poetic',
        locationContext: 'Oslo, Norway',
        weatherContext: 'Light snow',
        promptSetName: 'Late Night',
      });
      req.flush(EMPTY_RESPONSE);
    });

    it('sends inner-shout provider value when specified', () => {
      service.getRecommendations('jazz', 'inner-shout').subscribe();
      const req = httpMock.expectOne('/api/recommendations');
      expect(req.request.body.provider).toBe('inner-shout');
      req.flush(EMPTY_RESPONSE);
    });

    it('defaults provider and mood when undefined is passed explicitly', () => {
      service.getRecommendations('jazz', undefined, undefined).subscribe();
      const req = httpMock.expectOne('/api/recommendations');
      expect(req.request.body.provider).toBe('gemini');
      expect(req.request.body.mood).toBe('normal');
      req.flush(EMPTY_RESPONSE);
    });

    it('coalesces explicit null context values to null', () => {
      service.getRecommendations('jazz', 'gemini', 'normal', null, null, null).subscribe();
      const req = httpMock.expectOne('/api/recommendations');
      expect(req.request.body.locationContext).toBeNull();
      expect(req.request.body.weatherContext).toBeNull();
      expect(req.request.body.promptSetName).toBeNull();
      req.flush(EMPTY_RESPONSE);
    });

    it('sends only locationContext when weather and prompt set are absent', () => {
      service.getRecommendations('jazz', 'gemini', 'normal', 'Rome, Italy').subscribe();
      const req = httpMock.expectOne('/api/recommendations');
      expect(req.request.body.locationContext).toBe('Rome, Italy');
      expect(req.request.body.weatherContext).toBeNull();
      expect(req.request.body.promptSetName).toBeNull();
      req.flush(EMPTY_RESPONSE);
    });

    it('sends only weatherContext when location and prompt set are absent', () => {
      service.getRecommendations('jazz', 'gemini', 'normal', undefined, 'Clear sky').subscribe();
      const req = httpMock.expectOne('/api/recommendations');
      expect(req.request.body.locationContext).toBeNull();
      expect(req.request.body.weatherContext).toBe('Clear sky');
      expect(req.request.body.promptSetName).toBeNull();
      req.flush(EMPTY_RESPONSE);
    });

    it('sends only promptSetName when location and weather are absent', () => {
      service
        .getRecommendations('jazz', 'gemini', 'normal', undefined, undefined, 'Default')
        .subscribe();
      const req = httpMock.expectOne('/api/recommendations');
      expect(req.request.body.locationContext).toBeNull();
      expect(req.request.body.weatherContext).toBeNull();
      expect(req.request.body.promptSetName).toBe('Default');
      req.flush(EMPTY_RESPONSE);
    });

    it('preserves empty-string context values (?? only coalesces null/undefined)', () => {
      service.getRecommendations('jazz', 'gemini', 'normal', '', '', '').subscribe();
      const req = httpMock.expectOne('/api/recommendations');
      expect(req.request.body.locationContext).toBe('');
      expect(req.request.body.weatherContext).toBe('');
      expect(req.request.body.promptSetName).toBe('');
      req.flush(EMPTY_RESPONSE);
    });
  });

  describe('response', () => {
    it('returns narrative and suggestions from the API', () => {
      const mockResponse: RecommendationResponse = {
        narrative: 'Try Blue in Green by Miles Davis.',
        suggestions: [
          { title: 'Blue in Green', artist: 'Miles Davis', album: 'Kind of Blue', inLocalLibrary: false },
        ],
        message: null,
        providerUsed: 'gemini',
        usedFallback: false,
        aiReplyEventId: 5,
      };

      let result: RecommendationResponse | undefined;
      service.getRecommendations('jazz?').subscribe(r => (result = r));
      httpMock.expectOne('/api/recommendations').flush(mockResponse);

      expect(result).toEqual(mockResponse);
    });
  });
});
