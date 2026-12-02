import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { MatSnackBar } from '@angular/material/snack-bar';
import { Observable, of, throwError } from 'rxjs';
import { vi } from 'vitest';
import { SuggestionCardComponent } from './suggestion-card.component';
import { TrackSuggestion } from '../../../../core/services/recommendation.service';
import { PlaylistService } from '../../../../core/services/playlist.service';
import { SessionService } from '../../../../core/services/session.service';

const COVER_BIG = 'https://cdn-images.dzcdn.net/images/cover/abc123/500x500-000000-80-0-0.jpg';
const COVER_XL = 'https://cdn-images.dzcdn.net/images/cover/abc123/1000x1000-000000-80-0-0.jpg';

const DISCOVERY: TrackSuggestion = {
  title: 'Blue in Green', artist: 'Miles Davis', album: 'Kind of Blue', inLocalLibrary: false,
};

const LOCAL: TrackSuggestion = {
  title: 'So What', artist: 'Miles Davis', album: 'Kind of Blue',
  inLocalLibrary: true, filePath: '/music/so-what.flac', durationSeconds: 545,
};

describe('SuggestionCardComponent', () => {
  let fixture: ComponentFixture<SuggestionCardComponent>;
  let component: SuggestionCardComponent;
  let snackBar: { open: ReturnType<typeof vi.fn> };
  let playlistService: { addToPlaylist: ReturnType<typeof vi.fn> };
  let sessionService: { logTrackEvent: ReturnType<typeof vi.fn> };

  async function setup(suggestion: TrackSuggestion, clementineUnavailable?: boolean) {
    snackBar = { open: vi.fn() };
    playlistService = { addToPlaylist: vi.fn(() => of(undefined)) };
    sessionService = { logTrackEvent: vi.fn(() => of(undefined)) };

    await TestBed.configureTestingModule({
      imports: [SuggestionCardComponent],
      providers: [
        provideZonelessChangeDetection(),
        { provide: MatSnackBar, useValue: snackBar },
        { provide: PlaylistService, useValue: playlistService },
        { provide: SessionService, useValue: sessionService },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(SuggestionCardComponent);
    component = fixture.componentInstance;
    fixture.componentRef.setInput('suggestion', suggestion);
    if (clementineUnavailable !== undefined) {
      fixture.componentRef.setInput('clementineUnavailable', clementineUnavailable);
    }
    fixture.detectChanges();
    await fixture.whenStable();
  }

  const el = (): HTMLElement => fixture.nativeElement;
  const q = <T extends Element = HTMLElement>(sel: string) => el().querySelector<T>(sel);

  // ---------- Album art (Deezer) ----------

  describe('album art', () => {
    it('renders Deezer cover_big URL with alt = album and no placeholder', async () => {
      await setup({ ...DISCOVERY, albumArtUrl: COVER_BIG });
      const img = q<HTMLImageElement>('img.art-img');
      expect(img).toBeTruthy();
      expect(img!.getAttribute('src')).toBe(COVER_BIG);
      expect(img!.getAttribute('alt')).toBe('Kind of Blue');
      expect(q('.art-placeholder')).toBeNull();
    });

    it('uses title as alt when album is null', async () => {
      await setup({ ...DISCOVERY, album: null, albumArtUrl: COVER_BIG });
      expect(q<HTMLImageElement>('img.art-img')!.getAttribute('alt')).toBe('Blue in Green');
    });

    it('renders Deezer cover_xl URL', async () => {
      await setup({ ...DISCOVERY, albumArtUrl: COVER_XL });
      expect(q<HTMLImageElement>('img.art-img')!.getAttribute('src')).toBe(COVER_XL);
      expect(q('.art-placeholder')).toBeNull();
    });

    for (const [label, value] of [['null', null], ['undefined', undefined], ['empty string', '']] as const) {
      it(`shows album placeholder when albumArtUrl is ${label}`, async () => {
        await setup({ ...DISCOVERY, albumArtUrl: value });
        expect(q('img.art-img')).toBeNull();
        expect(q('.art-placeholder mat-icon')!.textContent!.trim()).toBe('album');
      });
    }

    it('falls back to placeholder when the image fails to load', async () => {
      await setup({ ...DISCOVERY, albumArtUrl: COVER_BIG });
      expect(component.artFailed()).toBe(false);
      q('img.art-img')!.dispatchEvent(new Event('error'));
      fixture.detectChanges();
      await fixture.whenStable();
      expect(component.artFailed()).toBe(true);
      expect(q('img.art-img')).toBeNull();
      expect(q('.art-placeholder mat-icon')!.textContent!.trim()).toBe('album');
    });
  });

  // ---------- Track info ----------

  describe('track info', () => {
    it('shows title, artist and visible album', async () => {
      await setup(DISCOVERY);
      expect(q('.tile-title')!.textContent!.trim()).toBe('Blue in Green');
      expect(q('.tile-artist')!.textContent!.trim()).toBe('Miles Davis');
      const album = q('.tile-album')!;
      expect(album.textContent!.trim()).toBe('Kind of Blue');
      expect(album.style.visibility).toBe('visible');
    });

    it('hides album line when album is null', async () => {
      await setup({ ...DISCOVERY, album: null });
      expect(q('.tile-album')!.style.visibility).toBe('hidden');
    });
  });

  // ---------- Links ----------

  describe('links', () => {
    it('builds an encoded YouTube search URL on the discovery link', async () => {
      await setup({ ...DISCOVERY, artist: 'Simon & Garfunkel', title: 'The Boxer' });
      const a = q<HTMLAnchorElement>('a.footer-action--link')!;
      expect(a.getAttribute('href')).toBe(
        'https://www.youtube.com/results?search_query=Simon%20%26%20Garfunkel%20The%20Boxer');
      expect(component.youtubeUrl()).toBe(a.getAttribute('href'));
    });

    it('builds a Genius lyrics slug handling &, whitespace and punctuation', async () => {
      await setup({ ...DISCOVERY, artist: 'Simon  &  Garfunkel', title: "Mrs. Robinson (Live!)" });
      const a = q<HTMLAnchorElement>('a.footer-action--lyrics')!;
      expect(a.getAttribute('href')).toBe('https://genius.com/simon-and-garfunkel-mrs-robinson-live-lyrics');
    });

    it('lyrics link click does not log anything', async () => {
      await setup(DISCOVERY);
      q<HTMLAnchorElement>('a.footer-action--lyrics')!.dispatchEvent(
        new MouseEvent('click', { cancelable: true }));
      expect(sessionService.logTrackEvent).not.toHaveBeenCalled();
    });
  });

  // ---------- Template branches: local vs discovery ----------

  describe('local vs discovery', () => {
    it('discovery track: discovery class, YouTube link, no copy/Clementine buttons', async () => {
      await setup(DISCOVERY);
      const tile = q('.tile')!;
      expect(tile.classList).toContain('tile--discovery');
      expect(tile.classList).not.toContain('tile--local');
      expect(q('a.footer-action--link')).toBeTruthy();
      expect(q('.art-overlay-btn')).toBeNull();
      expect(q('.footer-action--btn')).toBeNull();
    });

    it('discovery track with clementineUnavailable: no discovery dimming class', async () => {
      await setup(DISCOVERY, true);
      expect(q('.tile')!.classList).not.toContain('tile--discovery');
      expect(q('a.footer-action--link')).toBeTruthy();
    });

    it('local track: local class, copy + Clementine buttons, no YouTube link', async () => {
      await setup(LOCAL);
      const tile = q('.tile')!;
      expect(tile.classList).toContain('tile--local');
      expect(tile.classList).not.toContain('tile--discovery');
      expect(q('.art-overlay-btn')!.getAttribute('aria-label'))
        .toBe('Copy Miles Davis – So What to clipboard');
      expect(q('.footer-action--btn')!.getAttribute('aria-label'))
        .toBe('Add Miles Davis – So What to Clementine playlist');
      expect(q('a.footer-action--link')).toBeNull();
    });

    it('local track with clementineUnavailable: hides Clementine button, keeps copy', async () => {
      await setup(LOCAL, true);
      expect(q('.footer-action--btn')).toBeNull();
      expect(q('.art-overlay-btn')).toBeTruthy();
      expect(q('.tile')!.classList).toContain('tile--local');
    });
  });

  // ---------- Clipboard ----------

  describe('copyToClipboard', () => {
    const originalClipboard = Object.getOwnPropertyDescriptor(navigator, 'clipboard');

    function stubClipboard(writeText: ReturnType<typeof vi.fn>) {
      Object.defineProperty(navigator, 'clipboard', { value: { writeText }, configurable: true });
    }

    afterEach(() => {
      if (originalClipboard) {
        Object.defineProperty(navigator, 'clipboard', originalClipboard);
      } else {
        delete (navigator as unknown as Record<string, unknown>)['clipboard'];
      }
    });

    it('copies "artist – title" and shows success snackbar', async () => {
      const writeText = vi.fn(() => Promise.resolve());
      stubClipboard(writeText);
      await setup(LOCAL);
      q<HTMLButtonElement>('.art-overlay-btn')!.click();
      await fixture.whenStable();
      await Promise.resolve();
      expect(writeText).toHaveBeenCalledWith('Miles Davis – So What');
      expect(snackBar.open).toHaveBeenCalledWith('Copied: Miles Davis – So What', undefined, { duration: 2000 });
    });

    it('shows failure snackbar when clipboard write rejects', async () => {
      const writeText = vi.fn(() => Promise.reject(new Error('denied')));
      stubClipboard(writeText);
      await setup(LOCAL);
      q<HTMLButtonElement>('.art-overlay-btn')!.click();
      await fixture.whenStable();
      await Promise.resolve();
      expect(snackBar.open).toHaveBeenCalledWith('Could not copy to clipboard', 'Dismiss', { duration: 4000 });
    });
  });

  // ---------- YouTube logging ----------

  describe('onYouTubeClick', () => {
    function clickYouTube() {
      const a = q<HTMLAnchorElement>('a.footer-action--link')!;
      // Prevent jsdom navigation attempts.
      a.addEventListener('click', e => e.preventDefault());
      a.dispatchEvent(new MouseEvent('click', { cancelable: true, bubbles: true }));
    }

    it('logs track-youtube with album and duration', async () => {
      await setup({ ...DISCOVERY, durationSeconds: 200 });
      clickYouTube();
      expect(sessionService.logTrackEvent).toHaveBeenCalledWith(
        'track-youtube', 'Miles Davis', 'Kind of Blue', 'Blue in Green', 200);
    });

    it('falls back to null for missing album and duration', async () => {
      await setup({ ...DISCOVERY, album: null });
      clickYouTube();
      expect(sessionService.logTrackEvent).toHaveBeenCalledWith(
        'track-youtube', 'Miles Davis', null, 'Blue in Green', null);
    });

    it('swallows logging errors', async () => {
      await setup(DISCOVERY);
      sessionService.logTrackEvent.mockReturnValue(throwError(() => new Error('boom')));
      expect(() => clickYouTube()).not.toThrow();
      expect(sessionService.logTrackEvent).toHaveBeenCalledTimes(1);
    });
  });

  // ---------- Add to Clementine ----------

  describe('addToClementine', () => {
    afterEach(() => vi.useRealTimers());

    const clickAdd = () => q<HTMLButtonElement>('.footer-action--btn')!.click();

    it('does nothing when the suggestion has no filePath', async () => {
      await setup({ ...LOCAL, filePath: undefined });
      clickAdd();
      expect(playlistService.addToPlaylist).not.toHaveBeenCalled();
      expect(component.addingToPlaylist()).toBe(false);
    });

    it('does nothing while an add is already in progress', async () => {
      await setup(LOCAL);
      component.addingToPlaylist.set(true);
      component.addToClementine();
      expect(playlistService.addToPlaylist).not.toHaveBeenCalled();
    });

    it('on success: snackbar, logs track-added, disables button then unlocks after ~1s', async () => {
      await setup(LOCAL);
      vi.useFakeTimers();
      clickAdd();
      expect(playlistService.addToPlaylist).toHaveBeenCalledWith(['/music/so-what.flac']);
      expect(snackBar.open).toHaveBeenCalledWith(
        'Added to Clementine: Miles Davis – So What', undefined, { duration: 2000 });
      expect(sessionService.logTrackEvent).toHaveBeenCalledWith(
        'track-added', 'Miles Davis', 'Kind of Blue', 'So What', 545);
      expect(component.addingToPlaylist()).toBe(true);
      fixture.detectChanges();
      expect(q<HTMLButtonElement>('.footer-action--btn')!.disabled).toBe(true);

      vi.advanceTimersByTime(999);
      expect(component.addingToPlaylist()).toBe(true);
      vi.advanceTimersByTime(1);
      expect(component.addingToPlaylist()).toBe(false);
      fixture.detectChanges();
      expect(q<HTMLButtonElement>('.footer-action--btn')!.disabled).toBe(false);
    });

    it('on success with null album/duration logs nulls and swallows log errors', async () => {
      await setup({ ...LOCAL, album: null, durationSeconds: undefined });
      sessionService.logTrackEvent.mockReturnValue(throwError(() => new Error('boom')));
      vi.useFakeTimers();
      expect(() => clickAdd()).not.toThrow();
      expect(sessionService.logTrackEvent).toHaveBeenCalledWith(
        'track-added', 'Miles Davis', null, 'So What', null);
      vi.advanceTimersByTime(1000);
      expect(component.addingToPlaylist()).toBe(false);
    });

    it('on error: failure snackbar, no log, unlocks after ~1s', async () => {
      await setup(LOCAL);
      playlistService.addToPlaylist.mockReturnValue(
        throwError(() => new Error('fail')) as Observable<void>);
      vi.useFakeTimers();
      clickAdd();
      expect(snackBar.open).toHaveBeenCalledWith(
        'Could not add to Clementine playlist', 'Dismiss', { duration: 4000 });
      expect(sessionService.logTrackEvent).not.toHaveBeenCalled();
      expect(component.addingToPlaylist()).toBe(true);
      vi.advanceTimersByTime(1000);
      expect(component.addingToPlaylist()).toBe(false);
    });

    it('ignores a second click during the 1s lock', async () => {
      await setup(LOCAL);
      vi.useFakeTimers();
      component.addToClementine();
      component.addToClementine();
      expect(playlistService.addToPlaylist).toHaveBeenCalledTimes(1);
      vi.advanceTimersByTime(1000);
      component.addToClementine();
      expect(playlistService.addToPlaylist).toHaveBeenCalledTimes(2);
    });
  });
});
