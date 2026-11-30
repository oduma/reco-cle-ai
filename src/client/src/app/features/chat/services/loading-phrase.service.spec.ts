import type { MockInstance } from 'vitest';
import { TestBed } from '@angular/core/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { LOADING_PHRASES, LoadingPhraseService } from './loading-phrase.service';

/** Exact copy of the 20 phrases from chat.component.ts (note U+2011 non-breaking hyphen in "pre‑chorus"). */
const EXPECTED_PHRASES = [
  'Holding the note',
  'Staying on the downbeat',
  'Lingering in the intro',
  'Looping the pre‑chorus',
  'Riding the sustain pedal',
  'Tuning up forever',
  'Hovering on the fermata',
  'Chilling in the green room',
  'Stuck in soundcheck mode',
  'Spinning the vinyl before the needle drops',
  'Hanging on the last chord',
  'Paused between tracks',
  'Letting the beat simmer',
  'Idling in the bridge',
  'Waiting for the bass to kick in',
  'Floating in reverb',
  'Queued in the playlist',
  'Stuck in the encore gap',
  'Listening to the orchestra warm up',
  'Waiting for the DJ to unmute',
];

const CHAR_MS = 45;
const PAUSE_MS = 1000;

/** Math.random() values mapping to deterministic indices: floor(r * 20). */
const R_INDEX_1 = 0.06; // -> 1  'Staying on the downbeat'
const R_INDEX_15 = 0.76; // -> 15 'Floating in reverb'
const R_INDEX_19 = 0.999; // -> 19 'Waiting for the DJ to unmute'
const R_INDEX_0 = 0; // -> 0  'Holding the note'

describe('LoadingPhraseService', () => {
  let service: LoadingPhraseService;
  let randomSpy: MockInstance<() => number>;

  beforeEach(() => {
    vi.useFakeTimers();
    randomSpy = vi.spyOn(Math, 'random');
    TestBed.configureTestingModule({
      providers: [provideZonelessChangeDetection(), LoadingPhraseService],
    });
    service = TestBed.inject(LoadingPhraseService);
  });

  afterEach(() => {
    service.stop();
    vi.clearAllTimers();
    vi.useRealTimers();
    vi.restoreAllMocks();
  });

  describe('LOADING_PHRASES', () => {
    it('contains exactly the 20 phrases copied verbatim from ChatComponent', () => {
      expect(LOADING_PHRASES).toHaveLength(20);
      expect([...LOADING_PHRASES]).toEqual(EXPECTED_PHRASES);
    });
  });

  describe('provisioning', () => {
    it('is not providedIn root (must be provided explicitly at component level)', () => {
      TestBed.resetTestingModule();
      TestBed.configureTestingModule({ providers: [provideZonelessChangeDetection()] });
      expect(() => TestBed.inject(LoadingPhraseService)).toThrow();
    });
  });

  describe('initial state', () => {
    it('initialises phrase to LOADING_PHRASES[0]', () => {
      expect(service.phrase()).toBe(LOADING_PHRASES[0]);
    });

    it('schedules no timers before start()', () => {
      expect(vi.getTimerCount()).toBe(0);
      expect(randomSpy).not.toHaveBeenCalled();
    });
  });

  describe('start()', () => {
    it('picks a random phrase and resets the displayed text to an empty string synchronously', () => {
      randomSpy.mockReturnValue(R_INDEX_1);

      service.start();

      expect(randomSpy).toHaveBeenCalledTimes(1);
      expect(service.phrase()).toBe('');
      expect(vi.getTimerCount()).toBe(1);
    });

    it('reveals exactly one more character every 45 ms', () => {
      randomSpy.mockReturnValue(R_INDEX_1);
      const target = LOADING_PHRASES[1];

      service.start();

      for (let i = 1; i <= target.length; i++) {
        vi.advanceTimersByTime(CHAR_MS - 1);
        expect(service.phrase()).toBe(target.slice(0, i - 1));
        vi.advanceTimersByTime(1);
        expect(service.phrase()).toBe(target.slice(0, i));
      }
      expect(service.phrase()).toBe(target);
    });

    it('holds the full phrase for 1000 ms, then begins a new random phrase', () => {
      randomSpy.mockReturnValueOnce(R_INDEX_1).mockReturnValueOnce(R_INDEX_15);
      const first = LOADING_PHRASES[1];
      const second = LOADING_PHRASES[15];

      service.start();
      vi.advanceTimersByTime(first.length * CHAR_MS);
      expect(service.phrase()).toBe(first);
      expect(vi.getTimerCount()).toBe(1);

      vi.advanceTimersByTime(PAUSE_MS - 1);
      expect(service.phrase()).toBe(first);
      expect(randomSpy).toHaveBeenCalledTimes(1);

      vi.advanceTimersByTime(1);
      expect(randomSpy).toHaveBeenCalledTimes(2);
      expect(service.phrase()).toBe('');
      expect(vi.getTimerCount()).toBe(1);

      vi.advanceTimersByTime(CHAR_MS);
      expect(service.phrase()).toBe(second.slice(0, 1));

      vi.advanceTimersByTime((second.length - 1) * CHAR_MS);
      expect(service.phrase()).toBe(second);
    });

    it('keeps cycling indefinitely with a single live timer', () => {
      randomSpy
        .mockReturnValueOnce(R_INDEX_0)
        .mockReturnValueOnce(R_INDEX_19)
        .mockReturnValueOnce(R_INDEX_1);
      const a = LOADING_PHRASES[0];
      const b = LOADING_PHRASES[19];

      service.start();
      vi.advanceTimersByTime(a.length * CHAR_MS + PAUSE_MS);
      vi.advanceTimersByTime(b.length * CHAR_MS);
      expect(service.phrase()).toBe(b);
      expect(vi.getTimerCount()).toBe(1);

      vi.advanceTimersByTime(PAUSE_MS);
      expect(randomSpy).toHaveBeenCalledTimes(3);
      expect(service.phrase()).toBe('');
      expect(vi.getTimerCount()).toBe(1);
    });

    it('maps Math.random to the full index range (0 -> first phrase, 0.999 -> last phrase)', () => {
      randomSpy.mockReturnValueOnce(R_INDEX_0);
      service.start();
      vi.advanceTimersByTime(LOADING_PHRASES[0].length * CHAR_MS);
      expect(service.phrase()).toBe(LOADING_PHRASES[0]);

      randomSpy.mockReturnValueOnce(R_INDEX_19);
      service.start();
      vi.advanceTimersByTime(LOADING_PHRASES[19].length * CHAR_MS);
      expect(service.phrase()).toBe(LOADING_PHRASES[19]);
    });

    it('restarts cleanly when called while already running (no double timers)', () => {
      randomSpy.mockReturnValueOnce(R_INDEX_1).mockReturnValueOnce(R_INDEX_15);
      const second = LOADING_PHRASES[15];

      service.start();
      vi.advanceTimersByTime(5 * CHAR_MS);
      expect(service.phrase()).toBe(LOADING_PHRASES[1].slice(0, 5));

      service.start();
      expect(vi.getTimerCount()).toBe(1);
      expect(service.phrase()).toBe('');

      vi.advanceTimersByTime(CHAR_MS);
      expect(service.phrase()).toBe(second.slice(0, 1));
      expect(vi.getTimerCount()).toBe(1);

      vi.advanceTimersByTime((second.length - 1) * CHAR_MS);
      expect(service.phrase()).toBe(second);
    });

    it('restarts cleanly when called during the 1000 ms pause', () => {
      randomSpy.mockReturnValueOnce(R_INDEX_1).mockReturnValueOnce(R_INDEX_15);

      service.start();
      vi.advanceTimersByTime(LOADING_PHRASES[1].length * CHAR_MS + 500);

      service.start();
      expect(vi.getTimerCount()).toBe(1);
      expect(service.phrase()).toBe('');
      expect(randomSpy).toHaveBeenCalledTimes(2);

      vi.advanceTimersByTime(CHAR_MS);
      expect(service.phrase()).toBe(LOADING_PHRASES[15].slice(0, 1));
    });
  });

  describe('stop()', () => {
    it('clears the active timer mid-reveal, leaving zero timers', () => {
      randomSpy.mockReturnValue(R_INDEX_1);
      service.start();
      vi.advanceTimersByTime(3 * CHAR_MS);

      service.stop();

      expect(vi.getTimerCount()).toBe(0);
    });

    it('freezes the displayed phrase after stopping', () => {
      randomSpy.mockReturnValue(R_INDEX_1);
      service.start();
      vi.advanceTimersByTime(3 * CHAR_MS);
      const frozen = service.phrase();

      service.stop();
      vi.advanceTimersByTime(60_000);

      expect(service.phrase()).toBe(frozen);
      expect(randomSpy).toHaveBeenCalledTimes(1);
    });

    it('clears the pending pause timer, leaving zero timers', () => {
      randomSpy.mockReturnValue(R_INDEX_1);
      service.start();
      vi.advanceTimersByTime(LOADING_PHRASES[1].length * CHAR_MS);

      service.stop();

      expect(vi.getTimerCount()).toBe(0);
    });

    it('is a safe no-op when idle (never started)', () => {
      expect(() => service.stop()).not.toThrow();
      expect(vi.getTimerCount()).toBe(0);
      expect(service.phrase()).toBe(LOADING_PHRASES[0]);
    });

    it('is a safe no-op when called twice in a row', () => {
      randomSpy.mockReturnValue(R_INDEX_1);
      service.start();
      service.stop();

      expect(() => service.stop()).not.toThrow();
      expect(vi.getTimerCount()).toBe(0);
    });

    it('allows start() again after stop()', () => {
      randomSpy.mockReturnValueOnce(R_INDEX_1).mockReturnValueOnce(R_INDEX_15);
      service.start();
      service.stop();

      service.start();

      expect(vi.getTimerCount()).toBe(1);
      vi.advanceTimersByTime(LOADING_PHRASES[15].length * CHAR_MS);
      expect(service.phrase()).toBe(LOADING_PHRASES[15]);
    });
  });

  describe('ngOnDestroy()', () => {
    it('clears the active timer, leaving zero timers', () => {
      randomSpy.mockReturnValue(R_INDEX_1);
      service.start();
      vi.advanceTimersByTime(2 * CHAR_MS);

      service.ngOnDestroy();

      expect(vi.getTimerCount()).toBe(0);
    });

    it('is a safe no-op when idle', () => {
      expect(() => service.ngOnDestroy()).not.toThrow();
      expect(vi.getTimerCount()).toBe(0);
    });

    it('is invoked when the providing injector is destroyed', () => {
      randomSpy.mockReturnValue(R_INDEX_1);
      service.start();
      expect(vi.getTimerCount()).toBe(1);

      TestBed.resetTestingModule();

      expect(vi.getTimerCount()).toBe(0);
    });
  });
});
