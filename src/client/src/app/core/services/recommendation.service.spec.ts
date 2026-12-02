import { TestBed } from '@angular/core/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting, HttpTestingController } from '@angular/common/http/testing';
import { RecommendationService, RecommendationResponse, ActiveTrack } from './recommendation.service';
import { RETRY_ON_502 } from '../interceptors/retry-502.interceptor';

const EMPTY_RESPONSE: RecommendationResponse = {
  narrative: '',
  suggestions: [],
  message: null,
  providerUsed: 'gemini',
  usedFallback: false,
  aiReplyEventId: 0,
  mode: 'recommend',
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
        mode: 'recommend',
        activeTracks: null,
      });
      expect(Object.keys(req.request.body)).toEqual([
        'prompt',
        'provider',
        'mood',
        'locationContext',
        'weatherContext',
        'promptSetName',
        'mode',
        'activeTracks',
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
        mode: 'recommend',
        activeTracks: null,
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

  describe('chat mode and active tracks (Epic #66 FR-1)', () => {
    const TRACKS: ActiveTrack[] = [
      { title: 'So What', artist: 'Miles Davis', album: 'Kind of Blue' },
      { title: 'Naima', artist: 'John Coltrane', album: null },
    ];

    it("defaults to mode 'recommend' with activeTracks null and RETRY_ON_502 true", () => {
      service.getRecommendations('jazz').subscribe();

      const req = httpMock.expectOne('/api/recommendations');
      expect(req.request.body.mode).toBe('recommend');
      expect(req.request.body.activeTracks).toBeNull();
      expect(req.request.context.get(RETRY_ON_502)).toBe(true);
      req.flush(EMPTY_RESPONSE);
    });

    it("sends mode 'discuss' with the exact activeTracks array", () => {
      service
        .getRecommendations('why this one?', 'gemini', 'normal', null, null, 'Default', 'discuss', TRACKS)
        .subscribe();

      const req = httpMock.expectOne('/api/recommendations');
      expect(req.request.body.mode).toBe('discuss');
      expect(req.request.body.activeTracks).toEqual(TRACKS);
      expect(req.request.body.activeTracks).toBe(TRACKS);
      expect(req.request.context.get(RETRY_ON_502)).toBe(true);
      req.flush({ ...EMPTY_RESPONSE, mode: 'discuss' });
    });

    it('coalesces an explicit null activeTracks to null', () => {
      service
        .getRecommendations('jazz', 'gemini', 'normal', null, null, null, 'discuss', null)
        .subscribe();

      const req = httpMock.expectOne('/api/recommendations');
      expect(req.request.body.mode).toBe('discuss');
      expect(req.request.body.activeTracks).toBeNull();
      req.flush(EMPTY_RESPONSE);
    });

    it('coalesces an explicit undefined activeTracks to null', () => {
      service
        .getRecommendations('jazz', 'gemini', 'normal', null, null, null, 'discuss', undefined)
        .subscribe();

      const req = httpMock.expectOne('/api/recommendations');
      expect(req.request.body.activeTracks).toBeNull();
      req.flush(EMPTY_RESPONSE);
    });

    it("defaults mode to 'recommend' when undefined is passed explicitly", () => {
      service
        .getRecommendations('jazz', 'gemini', 'normal', null, null, null, undefined, TRACKS)
        .subscribe();

      const req = httpMock.expectOne('/api/recommendations');
      expect(req.request.body.mode).toBe('recommend');
      expect(req.request.body.activeTracks).toEqual(TRACKS);
      req.flush(EMPTY_RESPONSE);
    });

    it('preserves an empty activeTracks array (?? only coalesces null/undefined)', () => {
      service
        .getRecommendations('jazz', 'gemini', 'normal', null, null, null, 'discuss', [])
        .subscribe();

      const req = httpMock.expectOne('/api/recommendations');
      expect(req.request.body.activeTracks).toEqual([]);
      req.flush(EMPTY_RESPONSE);
    });

    it('surfaces the response mode from the API', () => {
      let result: RecommendationResponse | undefined;
      service
        .getRecommendations('jazz', 'gemini', 'normal', null, null, null, 'discuss', TRACKS)
        .subscribe(r => (result = r));
      httpMock.expectOne('/api/recommendations').flush({ ...EMPTY_RESPONSE, mode: 'discuss' });

      expect(result?.mode).toBe('discuss');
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
        mode: 'discuss',
      };

      let result: RecommendationResponse | undefined;
      service.getRecommendations('jazz?').subscribe(r => (result = r));
      httpMock.expectOne('/api/recommendations').flush(mockResponse);

      expect(result).toEqual(mockResponse);
    });
  });
});
