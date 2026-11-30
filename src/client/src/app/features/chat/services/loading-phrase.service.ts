import { Injectable, OnDestroy, signal } from '@angular/core';

export const LOADING_PHRASES: readonly string[] = [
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

const CHAR_DELAY_MS = 45;
const PAUSE_DELAY_MS = 1000;

/** Typewriter-style cycling loading phrase. Provide at component level so it is destroyed with its host. */
@Injectable()
export class LoadingPhraseService implements OnDestroy {
  private readonly _phrase = signal(LOADING_PHRASES[0]);
  readonly phrase = this._phrase.asReadonly();

  private timeout: ReturnType<typeof setTimeout> | null = null;

  start(): void {
    this.typewriterStart(this.randomPhrase());
  }

  stop(): void {
    if (this.timeout !== null) {
      clearTimeout(this.timeout);
      this.timeout = null;
    }
  }

  ngOnDestroy(): void {
    this.stop();
  }

  private typewriterStart(phrase: string): void {
    this.stop();
    this.typeChar(phrase, 0);
  }

  private typeChar(phrase: string, i: number): void {
    this._phrase.set(phrase.slice(0, i));
    if (i < phrase.length) {
      this.timeout = setTimeout(() => this.typeChar(phrase, i + 1), CHAR_DELAY_MS);
    } else {
      this.timeout = setTimeout(() => this.typewriterStart(this.randomPhrase()), PAUSE_DELAY_MS);
    }
  }

  private randomPhrase(): string {
    return LOADING_PHRASES[Math.floor(Math.random() * LOADING_PHRASES.length)];
  }
}
