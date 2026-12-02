import { ComponentFixture, TestBed } from '@angular/core/testing';
import { DebugElement, Type, WritableSignal, provideZonelessChangeDetection, signal } from '@angular/core';
import { HttpErrorResponse, provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideAnimationsAsync } from '@angular/platform-browser/animations/async';
import { MatDialog } from '@angular/material/dialog';
import { By } from '@angular/platform-browser';
import { Subject, of, throwError } from 'rxjs';
import { vi } from 'vitest';

import { ChatComponent } from './chat.component';
import { ChatHeaderComponent } from './chat-header/chat-header.component';
import { MessageListComponent } from './message-list/message-list.component';
import { PromptInputComponent } from './prompt-input/prompt-input.component';
import { SuggestionsPanelComponent } from './suggestions-panel/suggestions-panel.component';
import { LoadingPhraseService } from './services/loading-phrase.service';
import type { ChatMessage } from './models/chat-message.model';
import {
  RecommendationResponse,
  RecommendationService,
  TrackSuggestion,
} from '../../core/services/recommendation.service';
import {
  EnrichedSuggestionsResponse,
  SessionHistoryResponse,
  SessionService,
} from '../../core/services/session.service';
import { SettingsResponse, SettingsService } from '../../core/services/settings.service';
import { GeoWeatherService } from '../../core/services/geo-weather.service';
import { PromptSetService } from '../../core/services/prompt-set.service';
import { RetryStatusService } from '../../core/services/retry-status.service';
import { PromptSet } from '../../core/models/prompt-set.model';
import { SettingsModalComponent } from '../settings/settings-modal.component';
import { MusicalDiaryModalComponent } from '../diary/musical-diary-modal/musical-diary-modal.component';

// ── Fixtures ──────────────────────────────────────────────────────────────────

const PROVIDER_KEY = 'reco-provider';
const GENERIC_ERROR = 'Something went wrong. Please try again.';

const TRACK_A: TrackSuggestion = { title: 'Blue in Green', artist: 'Miles Davis', album: 'Kind of Blue', inLocalLibrary: false };
const TRACK_B: TrackSuggestion = { title: 'So What', artist: 'Miles Davis', album: 'Kind of Blue', inLocalLibrary: false };

const DEFAULT_SET: PromptSet = { id: 1, name: 'Default', useSession: true, recommendationPrompt: 'p1' };
const SOLO_SET: PromptSet    = { id: 2, name: 'Solo', useSession: false, recommendationPrompt: 'p2' };

function reco(overrides: Partial<RecommendationResponse> = {}): RecommendationResponse {
  return {
    narrative: 'Try Blue in Green by Miles Davis.',
    suggestions: [TRACK_A],
    message: null,
    providerUsed: 'gemini',
    usedFallback: false,
    aiReplyEventId: 10,
    mode: 'recommend',
    ...overrides,
  };
}

const POPULATED_HISTORY: SessionHistoryResponse = {
  turns: [
    { role: 'user', text: 'some jazz', timestamp: '2026-11-01T10:00:00.000Z', eventId: 1, hasSuggestions: false, mood: null, mode: 'recommend' },
    { role: 'model', text: 'Here is jazz', timestamp: '2026-11-01T10:00:05.000Z', eventId: 2, hasSuggestions: true, mood: null, mode: 'recommend' },
    { role: 'user', text: 'darker', timestamp: '2026-11-01T10:01:00.000Z', eventId: 3, hasSuggestions: false, mood: 'noir', mode: 'recommend' },
    { role: 'model', text: 'Darker jazz', timestamp: '2026-11-01T10:01:05.000Z', eventId: 4, hasSuggestions: true, mood: null, mode: 'recommend' },
  ],
  activeReplyId: 4,
};

const EMPTY_HISTORY: SessionHistoryResponse = { turns: [], activeReplyId: null };

// ── Stubs ─────────────────────────────────────────────────────────────────────

let recoCalls: Subject<RecommendationResponse>[];
let recommendationStub: { getRecommendations: ReturnType<typeof vi.fn> };
let sessionStub: {
  getMemoryStatus: ReturnType<typeof vi.fn>;
  bustMemory: ReturnType<typeof vi.fn>;
  getHistory: ReturnType<typeof vi.fn>;
  getEnrichedSuggestions: ReturnType<typeof vi.fn>;
  setActiveReply: ReturnType<typeof vi.fn>;
  logTrackEvent: ReturnType<typeof vi.fn>;
};
let settingsStub: { getSettings: ReturnType<typeof vi.fn> };
let geoStub: {
  locationLabel: WritableSignal<string | null>;
  locationContext: WritableSignal<string | null>;
  weatherContext: WritableSignal<string | null>;
};
let promptSetStub: {
  promptSets: WritableSignal<PromptSet[]>;
  activePromptSet: WritableSignal<PromptSet | null>;
  init: ReturnType<typeof vi.fn>;
  setActive: ReturnType<typeof vi.fn>;
};
let dialogStub: { open: ReturnType<typeof vi.fn> };
let dialogCloseResult: unknown;
let loadingPhraseStub: {
  phrase: WritableSignal<string>;
  start: ReturnType<typeof vi.fn>;
  stop: ReturnType<typeof vi.fn>;
};
let fetchStub: ReturnType<typeof vi.fn>;

function buildStubs(): void {
  recoCalls = [];
  recommendationStub = {
    getRecommendations: vi.fn(() => {
      const s = new Subject<RecommendationResponse>();
      recoCalls.push(s);
      return s.asObservable();
    }),
  };

  sessionStub = {
    getMemoryStatus: vi.fn(() => of({ used: 3, total: 25 })),
    bustMemory: vi.fn(() => of(void 0)),
    getHistory: vi.fn(() => of(EMPTY_HISTORY)),
    getEnrichedSuggestions: vi.fn(() => of({ suggestions: [TRACK_B], message: null } as EnrichedSuggestionsResponse)),
    setActiveReply: vi.fn(() => of(void 0)),
    logTrackEvent: vi.fn(() => of(void 0)),
  };

  settingsStub = { getSettings: vi.fn(() => of({ settings: [] } as SettingsResponse)) };

  geoStub = {
    locationLabel: signal<string | null>('Lisbon, Portugal'),
    locationContext: signal<string | null>('The user is located in Lisbon, Portugal.'),
    weatherContext: signal<string | null>('Outside it is a clear sky, there is no wind and as temperature is Nice'),
  };

  const promptSets = signal<PromptSet[]>([DEFAULT_SET, SOLO_SET]);
  const activePromptSet = signal<PromptSet | null>(DEFAULT_SET);
  promptSetStub = {
    promptSets,
    activePromptSet,
    init: vi.fn(() => Promise.resolve()),
    setActive: vi.fn((name: string) => {
      activePromptSet.set(promptSets().find(ps => ps.name === name) ?? null);
      return of(void 0);
    }),
  };

  dialogCloseResult = undefined;
  dialogStub = { open: vi.fn(() => ({ afterClosed: () => of(dialogCloseResult) })) };

  loadingPhraseStub = { phrase: signal('Holding the note'), start: vi.fn(), stop: vi.fn() };

  fetchStub = vi.fn(() => Promise.resolve({ ok: true, text: () => Promise.resolve('') }));
}

// ── Harness ───────────────────────────────────────────────────────────────────

describe('ChatComponent (Smart Container)', () => {
  let fixture: ComponentFixture<ChatComponent>;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    buildStubs();
    try { localStorage.clear(); } catch { /* ignore */ }
    vi.stubGlobal('fetch', fetchStub);
  });

  afterEach(() => {
    httpMock?.verify();
    fixture?.destroy();
    vi.useRealTimers();
    vi.unstubAllGlobals();
    vi.restoreAllMocks();
    try { localStorage.clear(); } catch { /* ignore */ }
  });

  async function flushMicrotasks(): Promise<void> {
    for (let i = 0; i < 25; i++) await Promise.resolve();
  }

  async function settle(): Promise<void> {
    await flushMicrotasks();
    fixture.detectChanges();
    if (!vi.isFakeTimers()) await fixture.whenStable();
    fixture.detectChanges();
  }

  async function create(): Promise<void> {
    TestBed.configureTestingModule({
      imports: [ChatComponent],
      providers: [
        provideZonelessChangeDetection(),
        provideHttpClient(),
        provideHttpClientTesting(),
        provideAnimationsAsync(),
        { provide: RecommendationService, useValue: recommendationStub },
        { provide: SessionService, useValue: sessionStub },
        { provide: SettingsService, useValue: settingsStub },
        { provide: GeoWeatherService, useValue: geoStub },
        { provide: PromptSetService, useValue: promptSetStub },
      ],
    });
    // MatDialogModule (imported by the standalone component) re-provides MatDialog;
    // overrideProvider replaces it everywhere.
    TestBed.overrideProvider(MatDialog, { useValue: dialogStub });
    // Component-level provider override; overrideProvider (unlike overrideComponent)
    // keeps the AOT-compiled template so its branches are exercised and measured.
    TestBed.overrideProvider(LoadingPhraseService, { useValue: loadingPhraseStub });
    await TestBed.compileComponents();

    fixture = TestBed.createComponent(ChatComponent);
    httpMock = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    await settle();
  }

  function child<T>(type: Type<T>, label: string): DebugElement {
    const de = fixture.debugElement.query(By.directive(type));
    if (!de) throw new Error(`Expected <${label}> to be rendered by ChatComponent`);
    return de;
  }

  const header      = () => child(ChatHeaderComponent, 'app-chat-header').componentInstance as ChatHeaderComponent;
  const messageList = () => child(MessageListComponent, 'app-message-list').componentInstance as MessageListComponent;
  const promptInput = () => child(PromptInputComponent, 'app-prompt-input').componentInstance as PromptInputComponent;
  const panelDe     = () => fixture.debugElement.query(By.directive(SuggestionsPanelComponent));
  const panel       = () => panelDe().componentInstance as SuggestionsPanelComponent;
  const el          = () => fixture.nativeElement as HTMLElement;

  async function submit(text: string): Promise<void> {
    promptInput().promptSubmitted.emit(text);
    await settle();
  }

  async function respond(body: RecommendationResponse = reco(), index = recoCalls.length - 1): Promise<void> {
    recoCalls[index].next(body);
    recoCalls[index].complete();
    await settle();
  }

  async function fail(status: number, error: unknown, index = recoCalls.length - 1): Promise<void> {
    recoCalls[index].error(new HttpErrorResponse({ status, error }));
    await settle();
  }

  // ── Composition / initial render ────────────────────────────────────────────

  describe('composition', () => {
    it('renders header, message list and prompt input children inside the split layout', async () => {
      await create();
      expect(el().querySelector('.page-shell app-chat-header')).toBeTruthy();
      expect(el().querySelector('.split-layout .pane--chat app-message-list')).toBeTruthy();
      expect(el().querySelector('.split-layout .pane--chat app-prompt-input')).toBeTruthy();
      expect(el().querySelector('.split-layout .split-divider')).toBeTruthy();
      expect(el().querySelector('.split-layout .pane--reco')).toBeTruthy();
    });

    it('shows the reco empty state and no suggestions panel before the first send', async () => {
      await create();
      expect(panelDe()).toBeNull();
      expect(el().querySelector('.reco-empty-state')?.textContent)
        .toContain("This is where your mind's music will take shape.");
      expect(el().querySelector('.fallback-chip')).toBeNull();
    });

    it('passes header inputs from geo, prompt-set and memory state', async () => {
      await create();
      const h = header();
      expect(h.locationLabel()).toBe('Lisbon, Portugal');
      expect(h.promptSets()).toEqual([DEFAULT_SET, SOLO_SET]);
      expect(h.activePromptSetName()).toBe('Default');
      expect(h.memoryUsed()).toBe(3);
      expect(h.memoryTotal()).toBe(25);
      expect(h.sessionDisabled()).toBe(false);
    });

    it('passes a null activePromptSetName when no prompt set is active', async () => {
      promptSetStub.activePromptSet.set(null);
      await create();
      expect(header().activePromptSetName()).toBeNull();
      expect(header().sessionDisabled()).toBe(false);
    });

    it('passes initial message list and prompt input inputs', async () => {
      await create();
      const ml = messageList();
      expect(ml.messages()).toEqual([]);
      expect(ml.loading()).toBe(false);
      expect(ml.error()).toBeNull();
      expect(ml.errorIsRateLimit()).toBe(false);
      expect(ml.activeReplyId()).toBeNull();
      expect(ml.retryNotice()).toBeNull();
      expect(promptInput().loading()).toBe(false);
    });
  });

  // ── ngOnInit sequence ───────────────────────────────────────────────────────

  describe('ngOnInit', () => {
    it('awaits promptSetService.init() before refreshing memory and hydrating', async () => {
      let resolveInit!: () => void;
      promptSetStub.init.mockReturnValue(new Promise<void>(r => (resolveInit = r)));
      const pending = create();
      await flushMicrotasks();
      expect(promptSetStub.init).toHaveBeenCalledTimes(1);
      expect(sessionStub.getMemoryStatus).not.toHaveBeenCalled();
      expect(sessionStub.getHistory).not.toHaveBeenCalled();

      resolveInit();
      await pending;
      await settle();
      expect(sessionStub.getMemoryStatus).toHaveBeenCalledTimes(1);
      expect(settingsStub.getSettings).toHaveBeenCalledTimes(1);
      expect(fetchStub).toHaveBeenCalledWith('/trylines.txt');
      expect(sessionStub.getHistory).toHaveBeenCalledTimes(1);
    });

    it('useSession === false → memory 0/0, sessionDisabled, no memory fetch and no hydrate', async () => {
      promptSetStub.activePromptSet.set(SOLO_SET);
      await create();
      expect(sessionStub.getMemoryStatus).not.toHaveBeenCalled();
      expect(sessionStub.getHistory).not.toHaveBeenCalled();
      expect(header().memoryUsed()).toBe(0);
      expect(header().memoryTotal()).toBe(0);
      expect(header().sessionDisabled()).toBe(true);
      expect(settingsStub.getSettings).toHaveBeenCalledTimes(1);
    });

    it('useSession === true → refreshMemory + hydrate', async () => {
      await create();
      expect(sessionStub.getMemoryStatus).toHaveBeenCalledTimes(1);
      expect(sessionStub.getHistory).toHaveBeenCalledTimes(1);
    });

    it('no active prompt set → refreshMemory + hydrate', async () => {
      promptSetStub.activePromptSet.set(null);
      await create();
      expect(sessionStub.getMemoryStatus).toHaveBeenCalledTimes(1);
      expect(sessionStub.getHistory).toHaveBeenCalledTimes(1);
    });

    it('memory status error is silently ignored', async () => {
      sessionStub.getMemoryStatus.mockReturnValue(throwError(() => new Error('boom')));
      await create();
      expect(header().memoryUsed()).toBe(0);
    });

    it('settings load error is silently ignored (location/weather stay off)', async () => {
      settingsStub.getSettings.mockReturnValue(throwError(() => new Error('boom')));
      await create();
      await submit('jazz');
      expect(recommendationStub.getRecommendations).toHaveBeenCalledWith('jazz', 'gemini', 'normal', null, null, 'Default', 'recommend', null);
      await respond();
    });
  });

  // ── /trylines.txt ───────────────────────────────────────────────────────────

  describe('/trylines.txt', () => {
    it('strips the Try: "..." wrapper, ignores empty lines and picks displayHint via Math.random', async () => {
      fetchStub.mockResolvedValue({
        ok: true,
        text: () => Promise.resolve('Try: "Alpha one"\n\n   \nTry:   "Beta two"\nGamma three\n'),
      });
      vi.spyOn(Math, 'random').mockReturnValue(0.5);
      await create();
      expect(fetchStub).toHaveBeenCalledWith('/trylines.txt');
      expect(promptInput().tryLines()).toEqual(['Alpha one', 'Beta two', 'Gamma three']);
      expect(messageList().displayHint()).toBe('Beta two');
    });

    it('picks the first line when Math.random returns 0', async () => {
      fetchStub.mockResolvedValue({ ok: true, text: () => Promise.resolve('Try: "Alpha"\nTry: "Beta"\n') });
      vi.spyOn(Math, 'random').mockReturnValue(0);
      await create();
      expect(messageList().displayHint()).toBe('Alpha');
    });

    it('leaves tryLines and displayHint empty when the file has no usable lines', async () => {
      fetchStub.mockResolvedValue({ ok: true, text: () => Promise.resolve('\n  \n') });
      await create();
      expect(promptInput().tryLines()).toEqual([]);
      expect(messageList().displayHint()).toBe('');
    });

    it('silently degrades when the fetch fails and still hydrates', async () => {
      fetchStub.mockRejectedValue(new Error('offline'));
      await create();
      expect(promptInput().tryLines()).toEqual([]);
      expect(messageList().displayHint()).toBe('');
      expect(sessionStub.getHistory).toHaveBeenCalledTimes(1);
    });
  });

  // ── Normal send ─────────────────────────────────────────────────────────────

  describe('sending a prompt', () => {
    it('defaults provider to "gemini" when localStorage is empty and passes default args', async () => {
      await create();
      await submit('jazz');
      expect(recommendationStub.getRecommendations).toHaveBeenCalledTimes(1);
      expect(recommendationStub.getRecommendations).toHaveBeenCalledWith('jazz', 'gemini', 'normal', null, null, 'Default', 'recommend', null);
      await respond();
    });

    it('uses the stored provider, location/weather context when enabled, and the active prompt set name', async () => {
      localStorage.setItem(PROVIDER_KEY, 'inner-shout');
      settingsStub.getSettings.mockReturnValue(of({
        settings: [
          { key: 'USE_USER_LOCATION', value: 'true' },
          { key: 'USE_CURRENT_WEATHER', value: 'true' },
        ],
      }));
      await create();
      await submit('jazz');
      expect(recommendationStub.getRecommendations).toHaveBeenCalledWith(
        'jazz',
        'inner-shout',
        'normal',
        'The user is located in Lisbon, Portugal.',
        'Outside it is a clear sky, there is no wind and as temperature is Nice',
        'Default',
        'recommend',
        null,
      );
      await respond();
    });

    it('treats null / non-"true" setting values as disabled', async () => {
      settingsStub.getSettings.mockReturnValue(of({
        settings: [
          { key: 'USE_USER_LOCATION', value: null },
          { key: 'USE_CURRENT_WEATHER', value: 'false' },
        ],
      }));
      await create();
      await submit('jazz');
      expect(recommendationStub.getRecommendations).toHaveBeenCalledWith('jazz', 'gemini', 'normal', null, null, 'Default', 'recommend', null);
      await respond();
    });

    it('passes only location when weather is disabled', async () => {
      settingsStub.getSettings.mockReturnValue(of({ settings: [{ key: 'USE_USER_LOCATION', value: 'true' }] }));
      await create();
      await submit('jazz');
      expect(recommendationStub.getRecommendations).toHaveBeenCalledWith(
        'jazz', 'gemini', 'normal', 'The user is located in Lisbon, Portugal.', null, 'Default', 'recommend', null);
      await respond();
    });

    it('passes a null promptSetName when no prompt set is active', async () => {
      promptSetStub.activePromptSet.set(null);
      await create();
      await submit('jazz');
      expect(recommendationStub.getRecommendations).toHaveBeenCalledWith('jazz', 'gemini', 'normal', null, null, null, 'recommend', null);
      await respond();
    });

    it('enters the pending loading state with the user message appended', async () => {
      await create();
      await submit('jazz');

      const ml = messageList();
      expect(ml.loading()).toBe(true);
      expect(promptInput().loading()).toBe(true);
      expect(ml.messages().length).toBe(1);
      expect(ml.messages()[0]).toEqual(expect.objectContaining({ role: 'user', text: 'jazz', mood: 'normal' }));
      expect(ml.messages()[0].timestamp).toBeInstanceOf(Date);
      expect(ml.error()).toBeNull();
      // right pane switches to the suggestions panel in loading state
      expect(panelDe()).toBeTruthy();
      expect(panel().loading()).toBe(true);
      expect(panel().error()).toBe(false);
      expect(panel().loadingLabel()).toBe('Holding the note');

      await respond();
    });

    it('on success appends the model reply, sets active reply, populates suggestions and refreshes memory', async () => {
      await create();
      expect(sessionStub.getMemoryStatus).toHaveBeenCalledTimes(1);
      await submit('jazz');
      await respond(reco({ message: 'note', aiReplyEventId: 42 }));

      const ml = messageList();
      expect(ml.loading()).toBe(false);
      expect(promptInput().loading()).toBe(false);
      expect(ml.messages().length).toBe(2);
      expect(ml.messages()[1]).toEqual(expect.objectContaining({
        role: 'model',
        text: 'Try Blue in Green by Miles Davis.',
        eventId: 42,
        hasSuggestions: true,
      }));
      expect(ml.activeReplyId()).toBe(42);
      expect(panel().suggestions()).toEqual([TRACK_A]);
      expect(panel().message()).toBe('note');
      expect(panel().loading()).toBe(false);
      expect(panel().clementineUnavailable()).toBe(false);
      expect(sessionStub.getMemoryStatus).toHaveBeenCalledTimes(2);
    });

    it('marks hasSuggestions false on the model message when the reply has no tracks', async () => {
      await create();
      await submit('jazz');
      await respond(reco({ suggestions: [] }));
      expect(messageList().messages()[1].hasSuggestions).toBe(false);
    });

    it('flags clementineUnavailable when the server message says the local library is unavailable', async () => {
      await create();
      await submit('jazz');
      await respond(reco({ message: 'Your local library is currently unavailable.' }));
      expect(panel().clementineUnavailable()).toBe(true);
    });

    it('does not refresh memory from the server after a reply when the session is disabled', async () => {
      promptSetStub.activePromptSet.set(SOLO_SET);
      await create();
      await submit('jazz');
      await respond();
      expect(sessionStub.getMemoryStatus).not.toHaveBeenCalled();
      expect(header().memoryUsed()).toBe(0);
      expect(header().memoryTotal()).toBe(0);
    });
  });

  // ── Errors ──────────────────────────────────────────────────────────────────

  describe('error handling', () => {
    it('uses err.error.error as the error text when provided', async () => {
      await create();
      await submit('jazz');
      await fail(500, { error: 'The AI service is temporarily unavailable. Please try again.' });

      const ml = messageList();
      expect(ml.error()).toBe('The AI service is temporarily unavailable. Please try again.');
      expect(ml.errorIsRateLimit()).toBe(false);
      expect(ml.loading()).toBe(false);
      expect(panel().error()).toBe(true);
      expect(panel().loading()).toBe(false);
    });

    it('falls back to the generic error text when the body has no error field', async () => {
      await create();
      await submit('jazz');
      await fail(500, null);
      expect(messageList().error()).toBe(GENERIC_ERROR);
    });

    it('falls back to the generic error text when the body error field is missing', async () => {
      await create();
      await submit('jazz');
      await fail(503, { detail: 'x' });
      expect(messageList().error()).toBe(GENERIC_ERROR);
    });

    it('sets the rate-limit flag on HTTP 429', async () => {
      await create();
      await submit('jazz');
      await fail(429, { error: 'Slow down' });
      expect(messageList().errorIsRateLimit()).toBe(true);
      expect(messageList().error()).toBe('Slow down');
    });

    it('clears a previous error and rate-limit flag when sending again', async () => {
      await create();
      await submit('jazz');
      await fail(429, { error: 'Slow down' });
      await submit('jazz again');
      expect(messageList().error()).toBeNull();
      expect(messageList().errorIsRateLimit()).toBe(false);
      expect(panel().error()).toBe(false);
      await respond();
    });
  });

  // ── RetryStatusService / LoadingPhraseService pass-through ──────────────────

  describe('child input pass-through', () => {
    it('passes RetryStatusService.retryNotice() to <app-message-list>', async () => {
      await create();
      const retry = TestBed.inject(RetryStatusService);
      retry.setRetrying(2, 4);
      await settle();
      expect(messageList().retryNotice()).toBe('The AI is a bit busy right now… retrying (2/4)');
      retry.clear();
      await settle();
      expect(messageList().retryNotice()).toBeNull();
    });

    it('passes LoadingPhraseService.phrase() to <app-message-list> and the suggestions panel', async () => {
      await create();
      loadingPhraseStub.phrase.set('Floating in reverb');
      await submit('jazz');
      expect(messageList().loadingPhrase()).toBe('Floating in reverb');
      expect(panel().loadingLabel()).toBe('Floating in reverb');
      await respond();
    });

    it('calls LoadingPhraseService.start() when loading turns on and stop() when it turns off', async () => {
      await create();
      expect(loadingPhraseStub.start).not.toHaveBeenCalled();

      await submit('jazz');
      expect(loadingPhraseStub.start).toHaveBeenCalledTimes(1);
      const stopsBefore = loadingPhraseStub.stop.mock.calls.length;

      await respond();
      expect(loadingPhraseStub.stop.mock.calls.length).toBeGreaterThan(stopsBefore);
      expect(loadingPhraseStub.start).toHaveBeenCalledTimes(1);
    });

    it('calls LoadingPhraseService.stop() when loading ends in an error', async () => {
      await create();
      await submit('jazz');
      const stopsBefore = loadingPhraseStub.stop.mock.calls.length;
      await fail(500, null);
      expect(loadingPhraseStub.stop.mock.calls.length).toBeGreaterThan(stopsBefore);
    });
  });

  // ── Fallback chip ───────────────────────────────────────────────────────────

  describe('fallback chip', () => {
    it('is not shown when the response did not use the fallback', async () => {
      await create();
      await submit('jazz');
      await respond(reco({ usedFallback: false }));
      expect(el().querySelector('.fallback-chip')).toBeNull();
    });

    it('is shown for 8000 ms after a fallback response and then disappears', async () => {
      await create();
      vi.useFakeTimers();
      await submit('jazz');
      await respond(reco({ usedFallback: true }));

      const chip = el().querySelector('.fallback-chip');
      expect(chip).toBeTruthy();
      expect(chip?.getAttribute('role')).toBe('status');
      expect(chip?.textContent).toContain('Inner Voice unavailable — Cosmic Voice stepped in');

      vi.advanceTimersByTime(7999);
      fixture.detectChanges();
      expect(el().querySelector('.fallback-chip')).toBeTruthy();

      vi.advanceTimersByTime(1);
      fixture.detectChanges();
      expect(el().querySelector('.fallback-chip')).toBeNull();
    });

    it('re-scheduling clears the prior timer so the chip lasts 8000 ms from the latest fallback', async () => {
      await create();
      vi.useFakeTimers();
      await submit('one');
      await respond(reco({ usedFallback: true, aiReplyEventId: 1 }));

      vi.advanceTimersByTime(5000);
      await submit('two');
      // a new send hides the chip until the next response
      expect(el().querySelector('.fallback-chip')).toBeNull();
      await respond(reco({ usedFallback: true, aiReplyEventId: 2 }));
      expect(el().querySelector('.fallback-chip')).toBeTruthy();

      // the first timer would have fired at t = 8000 (3000 ms from now)
      vi.advanceTimersByTime(5000);
      fixture.detectChanges();
      expect(el().querySelector('.fallback-chip')).toBeTruthy();

      vi.advanceTimersByTime(3000);
      fixture.detectChanges();
      expect(el().querySelector('.fallback-chip')).toBeNull();
    });

    it('ngOnDestroy clears the pending fallback timer', async () => {
      await create();
      vi.useFakeTimers();
      const setSpy = vi.spyOn(globalThis, 'setTimeout');
      const clearSpy = vi.spyOn(globalThis, 'clearTimeout');

      await submit('jazz');
      await respond(reco({ usedFallback: true }));

      const idx = setSpy.mock.calls.findIndex(c => c[1] === 8000);
      expect(idx).toBeGreaterThanOrEqual(0);
      const handle = setSpy.mock.results[idx].value;

      fixture.destroy();
      expect(clearSpy).toHaveBeenCalledWith(handle);
    });

    it('ngOnDestroy without a pending fallback timer does not throw', async () => {
      await create();
      expect(() => fixture.destroy()).not.toThrow();
    });
  });

  // ── Mood re-send ────────────────────────────────────────────────────────────

  describe('mood re-send', () => {
    async function sendAndReply(): Promise<ChatMessage> {
      await submit('jazz');
      await respond();
      return messageList().messages()[0];
    }

    it('ignores a selection equal to the message mood', async () => {
      await create();
      const userMsg = await sendAndReply();
      messageList().moodSelected.emit({ mood: 'normal', message: userMsg });
      await settle();
      expect(recommendationStub.getRecommendations).toHaveBeenCalledTimes(1);
      expect(messageList().messages().length).toBe(2);
    });

    it('treats a message without a mood as "normal"', async () => {
      await create();
      const msg: ChatMessage = { role: 'user', text: 'legacy', timestamp: new Date() };
      messageList().moodSelected.emit({ mood: 'normal', message: msg });
      await settle();
      expect(recommendationStub.getRecommendations).not.toHaveBeenCalled();
    });

    it('ignores mood selection while a request is loading', async () => {
      await create();
      await submit('jazz');
      const userMsg = messageList().messages()[0];
      messageList().moodSelected.emit({ mood: 'poetic', message: userMsg });
      await settle();
      expect(recommendationStub.getRecommendations).toHaveBeenCalledTimes(1);
      expect(messageList().messages().length).toBe(1);
      await respond();
    });

    it('re-sends the same text with the new mood and appends a user message annotated with that mood', async () => {
      localStorage.setItem(PROVIDER_KEY, 'inner-whisper');
      await create();
      const userMsg = await sendAndReply();

      messageList().moodSelected.emit({ mood: 'poetic', message: userMsg });
      await settle();

      expect(recommendationStub.getRecommendations).toHaveBeenCalledTimes(2);
      expect(recommendationStub.getRecommendations).toHaveBeenLastCalledWith('jazz', 'inner-whisper', 'poetic', null, null, 'Default', 'recommend', null);
      const msgs = messageList().messages();
      expect(msgs.length).toBe(3);
      expect(msgs[2]).toEqual(expect.objectContaining({ role: 'user', text: 'jazz', mood: 'poetic' }));
      expect(messageList().loading()).toBe(true);
      await respond();
    });
  });

  // ── Prompt-set switching ────────────────────────────────────────────────────

  describe('prompt-set switching (onPromptSetChange)', () => {
    async function createWithHistory(): Promise<void> {
      sessionStub.getHistory.mockReturnValue(of(POPULATED_HISTORY));
      await create();
      expect(messageList().messages().length).toBe(4);
    }

    it('useSession true → clears state, refreshes memory and re-hydrates for the new set', async () => {
      const other: PromptSet = { id: 3, name: 'Other', useSession: true, recommendationPrompt: 'p3' };
      promptSetStub.promptSets.set([DEFAULT_SET, SOLO_SET, other]);
      await createWithHistory();
      sessionStub.getHistory.mockReturnValue(of({
        turns: [{ role: 'user', text: 'other set', timestamp: '2026-11-02T10:00:00.000Z', eventId: 9, hasSuggestions: false, mood: null }],
        activeReplyId: null,
      }));
      sessionStub.getMemoryStatus.mockReturnValue(of({ used: 7, total: 25 }));

      header().promptSetChanged.emit('Other');
      await settle();

      expect(promptSetStub.setActive).toHaveBeenCalledWith('Other');
      expect(sessionStub.getHistory).toHaveBeenCalledTimes(2);
      expect(messageList().messages().map(m => m.text)).toEqual(['other set']);
      expect(messageList().activeReplyId()).toBeNull();
      expect(panelDe()).toBeNull();
      expect(header().memoryUsed()).toBe(7);
      expect(header().activePromptSetName()).toBe('Other');
    });

    it('useSession false → clears chat/suggestions, memory 0/0, no hydrate', async () => {
      await createWithHistory();
      expect(panelDe()).toBeTruthy();

      header().promptSetChanged.emit('Solo');
      await settle();

      expect(promptSetStub.setActive).toHaveBeenCalledWith('Solo');
      expect(messageList().messages()).toEqual([]);
      expect(messageList().activeReplyId()).toBeNull();
      expect(panelDe()).toBeNull();
      expect(header().memoryUsed()).toBe(0);
      expect(header().memoryTotal()).toBe(0);
      expect(header().sessionDisabled()).toBe(true);
      expect(sessionStub.getHistory).toHaveBeenCalledTimes(1);
    });

    it('null active set after switching → clears state and shows memory 0/0 without hydrating', async () => {
      await createWithHistory();

      header().promptSetChanged.emit('Missing');
      await settle();

      expect(promptSetStub.setActive).toHaveBeenCalledWith('Missing');
      expect(messageList().messages()).toEqual([]);
      expect(header().memoryUsed()).toBe(0);
      expect(header().memoryTotal()).toBe(0);
      expect(sessionStub.getHistory).toHaveBeenCalledTimes(1);
    });

    it('setActive error → aborts without wiping state', async () => {
      await createWithHistory();
      promptSetStub.setActive.mockReturnValue(throwError(() => new Error('nope')));

      header().promptSetChanged.emit('Solo');
      await settle();

      expect(messageList().messages().length).toBe(4);
      expect(messageList().activeReplyId()).toBe(4);
      expect(panelDe()).toBeTruthy();
      expect(header().memoryUsed()).toBe(3);
      expect(sessionStub.getHistory).toHaveBeenCalledTimes(1);
    });
  });

  // ── Memory bust ─────────────────────────────────────────────────────────────

  describe('bustMemory', () => {
    it('on confirm → busts memory, zeroes usage and refreshes from the server', async () => {
      const confirmSpy = vi.fn(() => true);
      vi.stubGlobal('confirm', confirmSpy);
      await create();
      sessionStub.getMemoryStatus.mockReturnValue(of({ used: 0, total: 25 }));

      header().bustMemoryClicked.emit();
      await settle();

      expect(confirmSpy).toHaveBeenCalledWith('Clear all session memory? The AI will start fresh on your next question.');
      expect(sessionStub.bustMemory).toHaveBeenCalledTimes(1);
      expect(sessionStub.getMemoryStatus).toHaveBeenCalledTimes(2);
      expect(header().memoryUsed()).toBe(0);
      expect(header().memoryTotal()).toBe(25);
    });

    it('on cancel → does nothing', async () => {
      vi.stubGlobal('confirm', vi.fn(() => false));
      await create();
      header().bustMemoryClicked.emit();
      await settle();
      expect(sessionStub.bustMemory).not.toHaveBeenCalled();
      expect(header().memoryUsed()).toBe(3);
    });

    it('when the session is disabled → no confirm prompt and no bust', async () => {
      const confirmSpy = vi.fn(() => true);
      vi.stubGlobal('confirm', confirmSpy);
      promptSetStub.activePromptSet.set(SOLO_SET);
      await create();
      header().bustMemoryClicked.emit();
      await settle();
      expect(confirmSpy).not.toHaveBeenCalled();
      expect(sessionStub.bustMemory).not.toHaveBeenCalled();
    });

    it('bust error is silently ignored', async () => {
      vi.stubGlobal('confirm', vi.fn(() => true));
      sessionStub.bustMemory.mockReturnValue(throwError(() => new Error('boom')));
      await create();
      header().bustMemoryClicked.emit();
      await settle();
      expect(sessionStub.getMemoryStatus).toHaveBeenCalledTimes(1);
      expect(header().memoryUsed()).toBe(3);
    });
  });

  // ── Rewind (activateReply) ──────────────────────────────────────────────────

  describe('activateReply (rewind)', () => {
    async function createHydrated(): Promise<void> {
      sessionStub.getHistory.mockReturnValue(of(POPULATED_HISTORY));
      await create();
      sessionStub.getEnrichedSuggestions.mockClear();
    }

    it('is a no-op when the reply is already active', async () => {
      await createHydrated();
      messageList().activateReply.emit(4);
      await settle();
      expect(sessionStub.getEnrichedSuggestions).not.toHaveBeenCalled();
      expect(sessionStub.setActiveReply).not.toHaveBeenCalled();
    });

    it('fetches enriched suggestions, swaps the panel and persists the active reply', async () => {
      await createHydrated();
      const pending = new Subject<EnrichedSuggestionsResponse>();
      sessionStub.getEnrichedSuggestions.mockReturnValue(pending.asObservable());

      messageList().activateReply.emit(2);
      await settle();

      expect(sessionStub.getEnrichedSuggestions).toHaveBeenCalledWith(2);
      expect(sessionStub.setActiveReply).toHaveBeenCalledWith(2);
      expect(messageList().activeReplyId()).toBe(2);
      expect(panel().loading()).toBe(true);
      expect(panel().error()).toBe(false);

      pending.next({ suggestions: [TRACK_A], message: 'rewound' });
      pending.complete();
      await settle();

      expect(panel().suggestions()).toEqual([TRACK_A]);
      expect(panel().message()).toBe('rewound');
      expect(panel().loading()).toBe(false);
    });

    it('ignores a stale success response after another reply became active', async () => {
      await createHydrated();
      const first = new Subject<EnrichedSuggestionsResponse>();
      const second = new Subject<EnrichedSuggestionsResponse>();
      sessionStub.getEnrichedSuggestions.mockImplementation((id: number) =>
        (id === 2 ? first : second).asObservable());

      messageList().activateReply.emit(2);
      await settle();
      messageList().activateReply.emit(4);
      await settle();

      first.next({ suggestions: [TRACK_A], message: 'stale' });
      await settle();
      expect(panel().suggestions()).not.toEqual([TRACK_A]);
      expect(panel().message()).not.toBe('stale');
      expect(panel().loading()).toBe(true);

      second.next({ suggestions: [TRACK_B], message: 'fresh' });
      await settle();
      expect(panel().suggestions()).toEqual([TRACK_B]);
      expect(panel().message()).toBe('fresh');
      expect(panel().loading()).toBe(false);
    });

    it('ignores a stale error after another reply became active', async () => {
      await createHydrated();
      const first = new Subject<EnrichedSuggestionsResponse>();
      const second = new Subject<EnrichedSuggestionsResponse>();
      sessionStub.getEnrichedSuggestions.mockImplementation((id: number) =>
        (id === 2 ? first : second).asObservable());

      messageList().activateReply.emit(2);
      await settle();
      messageList().activateReply.emit(4);
      await settle();

      first.error(new Error('stale failure'));
      await settle();
      expect(panel().error()).toBe(false);
      expect(panel().loading()).toBe(true);
      second.next({ suggestions: [TRACK_B], message: null });
      await settle();
    });

    it('sets the suggestions error state on failure', async () => {
      await createHydrated();
      sessionStub.getEnrichedSuggestions.mockReturnValue(throwError(() => new Error('boom')));

      messageList().activateReply.emit(2);
      await settle();

      expect(panel().error()).toBe(true);
      expect(panel().loading()).toBe(false);
    });

    it('silently ignores a setActiveReply failure', async () => {
      await createHydrated();
      sessionStub.setActiveReply.mockReturnValue(throwError(() => new Error('boom')));
      messageList().activateReply.emit(2);
      await settle();
      expect(messageList().activeReplyId()).toBe(2);
      expect(panel().error()).toBe(false);
    });
  });

  // ── Hydration ───────────────────────────────────────────────────────────────

  describe('hydrate', () => {
    it('empty history → no messages, no suggestions panel, no enriched fetch', async () => {
      await create();
      expect(messageList().messages()).toEqual([]);
      expect(messageList().activeReplyId()).toBeNull();
      expect(panelDe()).toBeNull();
      expect(sessionStub.getEnrichedSuggestions).not.toHaveBeenCalled();
    });

    it('populated with activeReplyId → maps turns, restores moods and loads the active reply suggestions', async () => {
      sessionStub.getHistory.mockReturnValue(of(POPULATED_HISTORY));
      sessionStub.getEnrichedSuggestions.mockReturnValue(of({ suggestions: [TRACK_B], message: 'hydrated' }));
      await create();

      const msgs = messageList().messages();
      expect(msgs.length).toBe(4);
      expect(msgs[0]).toEqual({
        role: 'user',
        text: 'some jazz',
        timestamp: new Date('2026-11-01T10:00:00.000Z'),
        eventId: 1,
        hasSuggestions: false,
        mood: 'normal',
        mode: 'recommend',
      });
      expect(msgs[2].mood).toBe('noir');
      expect(msgs[3]).toEqual(expect.objectContaining({ role: 'model', text: 'Darker jazz', eventId: 4, hasSuggestions: true, mode: 'recommend' }));
      expect(messageList().activeReplyId()).toBe(4);
      expect(sessionStub.getEnrichedSuggestions).toHaveBeenCalledWith(4);
      expect(panel().suggestions()).toEqual([TRACK_B]);
      expect(panel().message()).toBe('hydrated');
      expect(panel().loading()).toBe(false);
    });

    it('populated with activeReplyId but enriched fetch fails → panel stops loading', async () => {
      sessionStub.getHistory.mockReturnValue(of(POPULATED_HISTORY));
      sessionStub.getEnrichedSuggestions.mockReturnValue(throwError(() => new Error('boom')));
      await create();
      expect(panelDe()).toBeTruthy();
      expect(panel().loading()).toBe(false);
    });

    it('populated without activeReplyId → messages restored, no suggestions panel', async () => {
      sessionStub.getHistory.mockReturnValue(of({ ...POPULATED_HISTORY, activeReplyId: null }));
      await create();
      expect(messageList().messages().length).toBe(4);
      expect(messageList().activeReplyId()).toBeNull();
      expect(sessionStub.getEnrichedSuggestions).not.toHaveBeenCalled();
      expect(panelDe()).toBeNull();
    });

    it('history failure is silent', async () => {
      sessionStub.getHistory.mockReturnValue(throwError(() => new Error('boom')));
      await create();
      expect(messageList().messages()).toEqual([]);
      expect(messageList().error()).toBeNull();
      expect(panelDe()).toBeNull();
    });
  });

  // ── Dialogs ─────────────────────────────────────────────────────────────────

  describe('dialogs', () => {
    it('openSettings → opens SettingsModalComponent', async () => {
      await create();
      header().openSettingsClicked.emit();
      await settle();
      expect(dialogStub.open).toHaveBeenCalledWith(SettingsModalComponent, expect.objectContaining({ autoFocus: false }));
    });

    it('openSettings truthy close → re-reads provider from localStorage and reloads env settings', async () => {
      await create();
      expect(settingsStub.getSettings).toHaveBeenCalledTimes(1);
      localStorage.setItem(PROVIDER_KEY, 'inner-whisper');
      settingsStub.getSettings.mockReturnValue(of({ settings: [{ key: 'USE_USER_LOCATION', value: 'true' }] }));
      dialogCloseResult = true;

      header().openSettingsClicked.emit();
      await settle();

      expect(settingsStub.getSettings).toHaveBeenCalledTimes(2);
      await submit('jazz');
      expect(recommendationStub.getRecommendations).toHaveBeenCalledWith(
        'jazz', 'inner-whisper', 'normal', 'The user is located in Lisbon, Portugal.', null, 'Default', 'recommend', null);
      await respond();
    });

    it('openSettings truthy close with no stored provider keeps the current provider', async () => {
      localStorage.setItem(PROVIDER_KEY, 'inner-shout');
      await create();
      localStorage.removeItem(PROVIDER_KEY);
      dialogCloseResult = true;

      header().openSettingsClicked.emit();
      await settle();

      expect(settingsStub.getSettings).toHaveBeenCalledTimes(2);
      await submit('jazz');
      expect(recommendationStub.getRecommendations).toHaveBeenCalledWith('jazz', 'inner-shout', 'normal', null, null, 'Default', 'recommend', null);
      await respond();
    });

    it('openSettings falsy close → does nothing', async () => {
      await create();
      localStorage.setItem(PROVIDER_KEY, 'inner-whisper');
      dialogCloseResult = undefined;

      header().openSettingsClicked.emit();
      await settle();

      expect(settingsStub.getSettings).toHaveBeenCalledTimes(1);
      await submit('jazz');
      expect(recommendationStub.getRecommendations).toHaveBeenCalledWith('jazz', 'gemini', 'normal', null, null, 'Default', 'recommend', null);
      await respond();
    });

    it('openDiary → opens MusicalDiaryModalComponent with { provider }', async () => {
      localStorage.setItem(PROVIDER_KEY, 'inner-shout');
      await create();
      header().openDiaryClicked.emit();
      await settle();
      expect(dialogStub.open).toHaveBeenCalledWith(
        MusicalDiaryModalComponent,
        expect.objectContaining({ data: { provider: 'inner-shout' }, autoFocus: false, maxWidth: '96vw' }),
      );
    });

    it('openDiary → passes the default provider "gemini" when none is stored', async () => {
      await create();
      header().openDiaryClicked.emit();
      await settle();
      expect(dialogStub.open).toHaveBeenCalledWith(
        MusicalDiaryModalComponent,
        expect.objectContaining({ data: { provider: 'gemini' } }),
      );
    });
  });

  // ── Discuss | Recommend mode wiring (Epic #66 FR-3 / FR-4 / FR-6.1) ────────

  describe('chat mode wiring', () => {
    // Track whose album is missing at runtime (legacy/untyped payloads) → must map to null
    const TRACK_NO_ALBUM = { title: 'Naima', artist: 'John Coltrane', album: undefined as unknown as null, inLocalLibrary: true };

    type Internals = {
      mode: () => string;
      suggestions: () => TrackSuggestion[];
      suggestionsMessage: () => string | null;
      hasSuggestions: () => boolean;
      suggestionsLoading: () => boolean;
      suggestionsError: () => boolean;
      activeReplyId: () => number | null;
    };
    const comp = () => fixture.componentInstance as unknown as Internals;

    function panelSnapshot() {
      const c = comp();
      return {
        suggestions: c.suggestions(),
        suggestionsMessage: c.suggestionsMessage(),
        hasSuggestions: c.hasSuggestions(),
        suggestionsLoading: c.suggestionsLoading(),
        suggestionsError: c.suggestionsError(),
        activeReplyId: c.activeReplyId(),
      };
    }

    const FROZEN_CARDS = {
      suggestions: [TRACK_A, TRACK_NO_ALBUM],
      suggestionsMessage: 'cards note',
      hasSuggestions: true,
      suggestionsLoading: false,
      suggestionsError: false,
      activeReplyId: 10,
    };

    const EMPTY_PANEL = {
      suggestions: [],
      suggestionsMessage: null,
      hasSuggestions: false,
      suggestionsLoading: false,
      suggestionsError: false,
      activeReplyId: null,
    };

    /** Recommend turn that leaves cards on screen with activeReplyId === 10. */
    async function seedCards(): Promise<void> {
      await submit('seed');
      await respond(reco({ suggestions: [TRACK_A, TRACK_NO_ALBUM], message: 'cards note', aiReplyEventId: 10 }));
      expect(panelSnapshot()).toEqual(FROZEN_CARDS);
    }

    async function switchMode(next: 'recommend' | 'discuss'): Promise<void> {
      promptInput().modeChange.emit(next);
      await settle();
    }

    const lastCallArgs = () => recommendationStub.getRecommendations.mock.lastCall as unknown[];
    const emptyTagline = () => el().querySelector('.reco-empty-state p')?.textContent?.trim();
    const TAGLINE = "This is where your mind's music will take shape.";

    // ── onModeChange ───────────────────────────────────────────────────────────

    it('defaults to recommend and binds mode() to <app-prompt-input>', async () => {
      await create();
      expect(comp().mode()).toBe('recommend');
      expect(promptInput().mode()).toBe('recommend');
    });

    it('onModeChange updates mode() and the bound prompt-input toggle', async () => {
      await create();
      await switchMode('discuss');
      expect(comp().mode()).toBe('discuss');
      expect(promptInput().mode()).toBe('discuss');
      await switchMode('recommend');
      expect(comp().mode()).toBe('recommend');
      expect(promptInput().mode()).toBe('recommend');
    });

    // ── AC-3 payloads ──────────────────────────────────────────────────────────

    describe('AC-3 request payload', () => {
      it('recommend mode with cards on screen sends mode recommend and activeTracks null', async () => {
        await create();
        await seedCards();
        await submit('more');
        expect(lastCallArgs()).toEqual(['more', 'gemini', 'normal', null, null, 'Default', 'recommend', null]);
        await respond();
      });

      it.each([
        ['useSession true', DEFAULT_SET],
        ['useSession false', SOLO_SET],
      ])('discuss mode with cards sends mapped activeTracks (%s prompt set)', async (_label, ps) => {
        promptSetStub.activePromptSet.set(ps);
        await create();
        await seedCards();
        await switchMode('discuss');
        await submit('why these?');
        expect(lastCallArgs()).toEqual([
          'why these?', 'gemini', 'normal', null, null, ps.name, 'discuss',
          [
            { title: 'Blue in Green', artist: 'Miles Davis', album: 'Kind of Blue' },
            { title: 'Naima', artist: 'John Coltrane', album: null },
          ],
        ]);
        await respond(reco({ mode: 'discuss', suggestions: [] }));
      });

      it('discuss mode without cards sends activeTracks null', async () => {
        await create();
        await switchMode('discuss');
        await submit('tell me about jazz');
        expect(lastCallArgs()).toEqual(['tell me about jazz', 'gemini', 'normal', null, null, 'Default', 'discuss', null]);
        await respond(reco({ mode: 'discuss', suggestions: [] }));
      });

      it('the user message carries the request mode', async () => {
        await create();
        await switchMode('discuss');
        await submit('hello');
        expect(messageList().messages()[0]).toEqual(expect.objectContaining({ role: 'user', text: 'hello', mode: 'discuss' }));
        await respond(reco({ mode: 'discuss', suggestions: [] }));
        await switchMode('recommend');
        await submit('jazz');
        expect(messageList().messages()[2]).toEqual(expect.objectContaining({ role: 'user', text: 'jazz', mode: 'recommend' }));
        await respond();
      });
    });

    // ── AC-4 Discuss freeze ────────────────────────────────────────────────────

    describe('AC-4 discuss freezes the right pane', () => {
      it('pending and success leave every panel signal untouched (cards on screen)', async () => {
        await create();
        await seedCards();
        await switchMode('discuss');

        await submit('why these?');
        expect(messageList().loading()).toBe(true);
        expect(panelSnapshot()).toEqual(FROZEN_CARDS);
        expect(panel().loading()).toBe(false);
        expect(panel().suggestions()).toEqual([TRACK_A, TRACK_NO_ALBUM]);

        const memCalls = sessionStub.getMemoryStatus.mock.calls.length;
        await respond(reco({ mode: 'discuss', suggestions: [TRACK_B], message: 'ignored', aiReplyEventId: 11, narrative: 'Because...' }));

        expect(panelSnapshot()).toEqual(FROZEN_CARDS);
        expect(messageList().loading()).toBe(false);
        expect(messageList().activeReplyId()).toBe(10);
        const model = messageList().messages().at(-1)!;
        expect(model).toEqual(expect.objectContaining({
          role: 'model', text: 'Because...', eventId: 11, hasSuggestions: false, mode: 'discuss',
        }));
        expect(sessionStub.getMemoryStatus.mock.calls.length).toBe(memCalls + 1);
      });

      it('success with usedFallback shows the fallback chip', async () => {
        await create();
        await seedCards();
        await switchMode('discuss');
        await submit('why?');
        await respond(reco({ mode: 'discuss', suggestions: [], usedFallback: true }));
        expect(el().querySelector('.fallback-chip')).toBeTruthy();
        expect(panelSnapshot()).toEqual(FROZEN_CARDS);
      });

      it.each([
        [500, { error: 'Server exploded' }, false],
        [429, { error: 'Slow down' }, true],
      ])('error %i shows the chat error banner but leaves the panel intact', async (status, body, isRateLimit) => {
        await create();
        await seedCards();
        await switchMode('discuss');
        await submit('why?');
        await fail(status, body);

        expect(messageList().error()).toBe(body.error);
        expect(messageList().errorIsRateLimit()).toBe(isRateLimit);
        expect(messageList().loading()).toBe(false);
        expect(el().querySelector('app-message-list')?.textContent).toContain(body.error);
        expect(panelSnapshot()).toEqual(FROZEN_CARDS);
        expect(comp().suggestionsError()).toBe(false);
        expect(panel().error()).toBe(false);
      });

      it('with no cards the .reco-empty-state tagline stays through loading and success', async () => {
        await create();
        await switchMode('discuss');
        await submit('hi');
        expect(messageList().loading()).toBe(true);
        expect(panelDe()).toBeNull();
        expect(emptyTagline()).toBe(TAGLINE);
        expect(panelSnapshot()).toEqual(EMPTY_PANEL);

        await respond(reco({ mode: 'discuss', suggestions: [], aiReplyEventId: 5 }));
        expect(panelDe()).toBeNull();
        expect(emptyTagline()).toBe(TAGLINE);
        expect(panelSnapshot()).toEqual(EMPTY_PANEL);
      });

      it('with no cards the .reco-empty-state tagline stays through an error', async () => {
        await create();
        await switchMode('discuss');
        await submit('hi');
        await fail(500, null);
        expect(messageList().error()).toBe(GENERIC_ERROR);
        expect(panelDe()).toBeNull();
        expect(emptyTagline()).toBe(TAGLINE);
        expect(panelSnapshot()).toEqual(EMPTY_PANEL);
      });
    });

    // ── AC-5 empty Recommend ───────────────────────────────────────────────────

    describe('AC-5 empty recommend response', () => {
      it('with prior cards: pending keeps cards, empty success preserves everything', async () => {
        await create();
        await seedCards();

        await submit('nothing please');
        // pending: loading flag on, cards/message not cleared
        expect(comp().suggestionsLoading()).toBe(true);
        expect(comp().hasSuggestions()).toBe(true);
        expect(comp().suggestions()).toEqual([TRACK_A, TRACK_NO_ALBUM]);
        expect(comp().suggestionsMessage()).toBe('cards note');

        await respond(reco({ suggestions: [], message: 'none', aiReplyEventId: 12 }));
        expect(panelSnapshot()).toEqual(FROZEN_CARDS);
        expect(messageList().messages().at(-1)).toEqual(expect.objectContaining({
          role: 'model', eventId: 12, hasSuggestions: false, mode: 'recommend',
        }));
      });

      it('without prior cards: returns to the empty state', async () => {
        await create();
        await submit('nothing please');
        expect(panelDe()).toBeTruthy();
        expect(panel().loading()).toBe(true);

        await respond(reco({ suggestions: [], message: 'none', aiReplyEventId: 12 }));
        expect(panelSnapshot()).toEqual(EMPTY_PANEL);
        expect(panelDe()).toBeNull();
        expect(emptyTagline()).toBe(TAGLINE);
        expect(messageList().messages().at(-1)).toEqual(expect.objectContaining({
          role: 'model', eventId: 12, hasSuggestions: false, mode: 'recommend',
        }));
      });
    });

    // ── Recommend non-empty ────────────────────────────────────────────────────

    describe('recommend with tracks', () => {
      it('replaces the cards, message and activeReplyId on success', async () => {
        await create();
        await seedCards();
        await submit('more');
        await respond(reco({ suggestions: [TRACK_B], message: 'fresh', aiReplyEventId: 20 }));
        expect(panelSnapshot()).toEqual({
          suggestions: [TRACK_B],
          suggestionsMessage: 'fresh',
          hasSuggestions: true,
          suggestionsLoading: false,
          suggestionsError: false,
          activeReplyId: 20,
        });
        expect(messageList().messages().at(-1)).toEqual(expect.objectContaining({
          role: 'model', eventId: 20, hasSuggestions: true, mode: 'recommend',
        }));
      });

      it('sets suggestionsError on failure (existing behaviour)', async () => {
        await create();
        await seedCards();
        await submit('more');
        await fail(500, null);
        expect(comp().suggestionsError()).toBe(true);
        expect(comp().suggestionsLoading()).toBe(false);
        expect(panel().error()).toBe(true);
      });
    });

    // ── Mode on messages ───────────────────────────────────────────────────────

    it('live model messages carry response.mode', async () => {
      await create();
      await submit('jazz');
      await respond(reco({ mode: 'recommend' }));
      expect(messageList().messages().at(-1)!.mode).toBe('recommend');
      await switchMode('discuss');
      await submit('why?');
      await respond(reco({ mode: 'discuss', suggestions: [] }));
      expect(messageList().messages().at(-1)!.mode).toBe('discuss');
    });

    it('hydrated user and model turns carry HistoryTurn.mode', async () => {
      sessionStub.getHistory.mockReturnValue(of({
        turns: [
          { role: 'user', text: 'q1', timestamp: '2026-11-01T10:00:00.000Z', eventId: 1, hasSuggestions: false, mood: null, mode: 'recommend' },
          { role: 'model', text: 'a1', timestamp: '2026-11-01T10:00:05.000Z', eventId: 2, hasSuggestions: true, mood: null, mode: 'recommend' },
          { role: 'user', text: 'q2', timestamp: '2026-11-01T10:01:00.000Z', eventId: 3, hasSuggestions: false, mood: null, mode: 'discuss' },
          { role: 'model', text: 'a2', timestamp: '2026-11-01T10:01:05.000Z', eventId: 4, hasSuggestions: false, mood: null, mode: 'discuss' },
        ],
        activeReplyId: 2,
      } as SessionHistoryResponse));
      await create();
      expect(messageList().messages().map(m => m.mode)).toEqual(['recommend', 'recommend', 'discuss', 'discuss']);
    });

    // ── AC-7 auto-switch to Discuss ────────────────────────────────────────────

    describe('AC-7 auto-switch to discuss after recommendations', () => {
      const AUTO_ON  = { settings: [{ key: 'AUTO_SWITCH_TO_DISCUSS_AFTER_RECOMMENDATIONS', value: 'true' }] } as SettingsResponse;
      const AUTO_OFF = { settings: [{ key: 'AUTO_SWITCH_TO_DISCUSS_AFTER_RECOMMENDATIONS', value: 'false' }] } as SettingsResponse;

      it('setting true + non-empty recommend reply flips mode() and the toggle to discuss', async () => {
        settingsStub.getSettings.mockReturnValue(of(AUTO_ON));
        await create();
        await submit('jazz');
        expect(comp().mode()).toBe('recommend');
        await respond(reco({ suggestions: [TRACK_A] }));
        expect(comp().mode()).toBe('discuss');
        expect(promptInput().mode()).toBe('discuss');
      });

      it.each([
        ['false', () => of(AUTO_OFF)],
        ['absent', () => of({ settings: [{ key: 'USE_USER_LOCATION', value: 'true' }] } as SettingsResponse)],
        ['null', () => of({ settings: [{ key: 'AUTO_SWITCH_TO_DISCUSS_AFTER_RECOMMENDATIONS', value: null }] } as SettingsResponse)],
        ['a GET error', () => throwError(() => new Error('boom'))],
      ])('setting %s keeps mode recommend after a non-empty reply', async (_label, settings) => {
        settingsStub.getSettings.mockReturnValue(settings());
        await create();
        await submit('jazz');
        await respond(reco({ suggestions: [TRACK_A] }));
        expect(comp().mode()).toBe('recommend');
      });

      it('does not flip on empty suggestions', async () => {
        settingsStub.getSettings.mockReturnValue(of(AUTO_ON));
        await create();
        await submit('jazz');
        await respond(reco({ suggestions: [] }));
        expect(comp().mode()).toBe('recommend');
      });

      it('does not flip on a recommend error', async () => {
        settingsStub.getSettings.mockReturnValue(of(AUTO_ON));
        await create();
        await submit('jazz');
        await fail(500, null);
        expect(comp().mode()).toBe('recommend');
      });

      it('does not flip when the response mode is discuss', async () => {
        settingsStub.getSettings.mockReturnValue(of(AUTO_ON));
        await create();
        await submit('jazz');
        await respond(reco({ suggestions: [TRACK_A], mode: 'discuss' }));
        expect(comp().mode()).toBe('recommend');
      });

      it('does not flip on hydration or rewind', async () => {
        settingsStub.getSettings.mockReturnValue(of(AUTO_ON));
        sessionStub.getHistory.mockReturnValue(of(POPULATED_HISTORY));
        await create();
        expect(comp().activeReplyId()).toBe(4);
        expect(comp().suggestions()).toEqual([TRACK_B]);
        expect(comp().mode()).toBe('recommend');

        sessionStub.getEnrichedSuggestions.mockReturnValue(of({ suggestions: [TRACK_A], message: null }));
        messageList().activateReply.emit(2);
        await settle();
        expect(comp().activeReplyId()).toBe(2);
        expect(comp().suggestions()).toEqual([TRACK_A]);
        expect(comp().mode()).toBe('recommend');
      });

      it('reloads the setting after the settings modal closes with a truthy save', async () => {
        settingsStub.getSettings.mockReturnValue(of(AUTO_OFF));
        await create();
        settingsStub.getSettings.mockReturnValue(of(AUTO_ON));
        dialogCloseResult = true;
        header().openSettingsClicked.emit();
        await settle();
        expect(settingsStub.getSettings).toHaveBeenCalledTimes(2);

        await submit('jazz');
        await respond(reco({ suggestions: [TRACK_A] }));
        expect(comp().mode()).toBe('discuss');
      });

      it('does not reload the setting on a falsy modal close', async () => {
        settingsStub.getSettings.mockReturnValue(of(AUTO_OFF));
        await create();
        settingsStub.getSettings.mockReturnValue(of(AUTO_ON));
        dialogCloseResult = false;
        header().openSettingsClicked.emit();
        await settle();
        expect(settingsStub.getSettings).toHaveBeenCalledTimes(1);

        await submit('jazz');
        await respond(reco({ suggestions: [TRACK_A] }));
        expect(comp().mode()).toBe('recommend');
      });
    });

    // ── FR-3.4 prompt-set switch resets mode ───────────────────────────────────

    describe('prompt-set switch and mode', () => {
      it.each([['Solo'], ['Default']])('resets mode to recommend after switching to %s succeeds', async name => {
        await create();
        await switchMode('discuss');
        header().promptSetChanged.emit(name);
        await settle();
        expect(promptSetStub.setActive).toHaveBeenCalledWith(name);
        expect(comp().mode()).toBe('recommend');
        expect(promptInput().mode()).toBe('recommend');
      });

      it('keeps the current mode when setActive fails', async () => {
        await create();
        await switchMode('discuss');
        promptSetStub.setActive.mockReturnValue(throwError(() => new Error('nope')));
        header().promptSetChanged.emit('Solo');
        await settle();
        expect(comp().mode()).toBe('discuss');
        expect(promptInput().mode()).toBe('discuss');
      });
    });

    // ── AC-9 mood re-send preserves the original turn's mode ───────────────────

    describe('AC-9 mood re-send mode', () => {
      it('recommend bubble re-sends as recommend (activeTracks null) while the toggle is on discuss', async () => {
        settingsStub.getSettings.mockReturnValue(of({
          settings: [{ key: 'AUTO_SWITCH_TO_DISCUSS_AFTER_RECOMMENDATIONS', value: 'true' }],
        } as SettingsResponse));
        await create();
        await submit('jazz');
        await respond(reco({ suggestions: [TRACK_A] }));
        expect(comp().mode()).toBe('discuss');

        const userMsg = messageList().messages()[0];
        messageList().moodSelected.emit({ mood: 'poetic', message: userMsg });
        await settle();

        expect(lastCallArgs()).toEqual(['jazz', 'gemini', 'poetic', null, null, 'Default', 'recommend', null]);
        expect(messageList().messages().at(-1)).toEqual(expect.objectContaining({ role: 'user', mood: 'poetic', mode: 'recommend' }));
        expect(comp().suggestionsLoading()).toBe(true);
        // the toggle itself is not changed by a re-send
        expect(comp().mode()).toBe('discuss');
        await respond(reco({ suggestions: [TRACK_B] }));
      });

      it('discuss bubble re-sends as discuss with activeTracks and a frozen panel while the toggle is on recommend', async () => {
        await create();
        await seedCards();
        await switchMode('discuss');
        await submit('why these?');
        await respond(reco({ mode: 'discuss', suggestions: [], aiReplyEventId: 11 }));
        await switchMode('recommend');

        const discussMsg = messageList().messages()[2];
        expect(discussMsg.mode).toBe('discuss');
        messageList().moodSelected.emit({ mood: 'noir', message: discussMsg });
        await settle();

        expect(lastCallArgs()).toEqual([
          'why these?', 'gemini', 'noir', null, null, 'Default', 'discuss',
          [
            { title: 'Blue in Green', artist: 'Miles Davis', album: 'Kind of Blue' },
            { title: 'Naima', artist: 'John Coltrane', album: null },
          ],
        ]);
        expect(panelSnapshot()).toEqual(FROZEN_CARDS);
        await respond(reco({ mode: 'discuss', suggestions: [TRACK_B], aiReplyEventId: 13 }));
        expect(panelSnapshot()).toEqual(FROZEN_CARDS);
        expect(comp().mode()).toBe('recommend');
      });

      it('a bubble without a mode falls back to the current toggle mode', async () => {
        await create();
        await switchMode('discuss');
        const legacy: ChatMessage = { role: 'user', text: 'legacy', timestamp: new Date(), mood: 'normal' };
        messageList().moodSelected.emit({ mood: 'humorous', message: legacy });
        await settle();
        expect(lastCallArgs()).toEqual(['legacy', 'gemini', 'humorous', null, null, 'Default', 'discuss', null]);
        await respond(reco({ mode: 'discuss', suggestions: [] }));
      });

      it('same-mood and loading guards still return early for a moded bubble', async () => {
        await create();
        await switchMode('discuss');
        await submit('hi');
        const msg = messageList().messages()[0];
        messageList().moodSelected.emit({ mood: 'poetic', message: msg }); // loading guard
        await settle();
        expect(recommendationStub.getRecommendations).toHaveBeenCalledTimes(1);
        await respond(reco({ mode: 'discuss', suggestions: [] }));

        messageList().moodSelected.emit({ mood: 'normal', message: msg }); // same-mood guard
        await settle();
        expect(recommendationStub.getRecommendations).toHaveBeenCalledTimes(1);
      });
    });
  });

  // ── Divider drag ────────────────────────────────────────────────────────────

  describe('split-pane divider', () => {
    const splitPercent = () => (fixture.componentInstance as unknown as { splitPercent: () => number }).splitPercent();

    function mockContainer(left: number, width: number): void {
      const container = el().querySelector('.split-layout') as HTMLElement;
      vi.spyOn(container, 'getBoundingClientRect').mockReturnValue({
        left, width, top: 0, right: left + width, bottom: 500, height: 500, x: left, y: 0, toJSON: () => ({}),
      } as DOMRect);
    }

    function mousedown(): MouseEvent {
      const ev = new MouseEvent('mousedown', { bubbles: true, cancelable: true });
      (el().querySelector('.split-divider') as HTMLElement).dispatchEvent(ev);
      return ev;
    }

    function mousemove(clientX: number): void {
      document.dispatchEvent(new MouseEvent('mousemove', { clientX, bubbles: true }));
    }

    function mouseup(): void {
      document.dispatchEvent(new MouseEvent('mouseup', { bubbles: true }));
    }

    it('starts at 40%', async () => {
      await create();
      expect(splitPercent()).toBe(40);
    });

    it('mousedown prevents default (no text selection while dragging)', async () => {
      await create();
      mockContainer(0, 1000);
      expect(mousedown().defaultPrevented).toBe(true);
    });

    it('follows the pointer within bounds, accounting for container left offset', async () => {
      await create();
      mockContainer(100, 1000);
      mousedown();
      mousemove(600);
      expect(splitPercent()).toBe(50);
    });

    it('clamps to the 25% minimum', async () => {
      await create();
      mockContainer(0, 1000);
      mousedown();
      mousemove(50);
      expect(splitPercent()).toBe(25);
    });

    it('clamps to the maximum ((w - 220) / w) * 100', async () => {
      await create();
      mockContainer(0, 1000);
      mousedown();
      mousemove(990);
      expect(splitPercent()).toBeCloseTo(((1000 - 220) / 1000) * 100, 10);
    });

    it('ignores mousemove when not dragging', async () => {
      await create();
      mockContainer(0, 1000);
      mousemove(600);
      expect(splitPercent()).toBe(40);
    });

    it('stops following the pointer after mouseup', async () => {
      await create();
      mockContainer(0, 1000);
      mousedown();
      mousemove(500);
      mouseup();
      mousemove(700);
      expect(splitPercent()).toBe(50);
    });

    it('ignores mousemove when the container width is 0', async () => {
      await create();
      mockContainer(0, 0);
      mousedown();
      mousemove(600);
      expect(splitPercent()).toBe(40);
    });
  });
});
