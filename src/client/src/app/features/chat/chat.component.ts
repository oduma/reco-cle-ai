import { Component, computed, signal, ViewChild, ElementRef, OnDestroy, OnInit, effect, HostListener, inject } from '@angular/core';
import { MatDialog, MatDialogModule } from '@angular/material/dialog';
import { MatIconModule } from '@angular/material/icon';
import { firstValueFrom } from 'rxjs';
import {
  ActiveTrack,
  RecommendationService,
  TrackSuggestion,
  Provider,
} from '../../core/services/recommendation.service';
import { SessionService } from '../../core/services/session.service';
import { SettingsService } from '../../core/services/settings.service';
import { GeoWeatherService } from '../../core/services/geo-weather.service';
import { PromptSetService } from '../../core/services/prompt-set.service';
import { RetryStatusService } from '../../core/services/retry-status.service';
import { SettingsModalComponent } from '../settings/settings-modal.component';
import { MusicalDiaryModalComponent } from '../diary/musical-diary-modal/musical-diary-modal.component';
import { SuggestionsPanelComponent } from './suggestions-panel/suggestions-panel.component';
import { ChatHeaderComponent } from './chat-header/chat-header.component';
import { MessageListComponent } from './message-list/message-list.component';
import { PromptInputComponent } from './prompt-input/prompt-input.component';
import { LoadingPhraseService } from './services/loading-phrase.service';
import { Mood } from '../../core/models/mood';
import { ChatMode } from '../../core/models/chat-mode';
import type { ChatMessage } from './models/chat-message.model';

const PROVIDER_KEY = 'reco-provider';

// Minimum right-pane width so at least one card is always visible
const ONE_CARD_MIN_PX = 220;
const SPLIT_MIN_PCT   = 25;

/** Smart container: orchestrates session, prompt sets, recommendations, dialogs and the split layout. */
@Component({
  selector: 'app-chat',
  standalone: true,
  imports: [
    MatDialogModule,
    MatIconModule,
    SuggestionsPanelComponent,
    ChatHeaderComponent,
    MessageListComponent,
    PromptInputComponent,
  ],
  providers: [LoadingPhraseService],
  templateUrl: './chat.component.html',
  styleUrl: './chat.component.scss',
})
export class ChatComponent implements OnInit, OnDestroy {
  @ViewChild('splitContainer') private containerRef!: ElementRef<HTMLElement>;

  private readonly recommendationService = inject(RecommendationService);
  private readonly sessionService = inject(SessionService);
  private readonly settingsService = inject(SettingsService);
  private readonly dialog = inject(MatDialog);
  protected readonly geoWeatherService = inject(GeoWeatherService);
  protected readonly promptSetService = inject(PromptSetService);
  protected readonly retryStatus = inject(RetryStatusService);
  protected readonly loadingPhrase = inject(LoadingPhraseService);

  protected messages = signal<ChatMessage[]>([]);
  protected loading = signal(false);
  protected error = signal<string | null>(null);
  protected errorIsRateLimit = signal(false);

  protected suggestions = signal<TrackSuggestion[]>([]);
  protected suggestionsLoading = signal(false);
  protected suggestionsError = signal(false);
  protected suggestionsMessage = signal<string | null>(null);
  protected hasSuggestions = signal(false);

  protected activeReplyId = signal<number | null>(null);

  protected mode = signal<ChatMode>('recommend');

  protected tryLines    = signal<string[]>([]);
  protected displayHint = signal('');

  protected provider = signal<Provider>(
    (localStorage.getItem(PROVIDER_KEY) as Provider) ?? 'gemini'
  );
  protected usedFallback = signal(false);

  private useLocation = signal(false);
  private useWeather  = signal(false);
  private autoSwitchToDiscuss = signal(false);

  protected memoryUsed  = signal(0);
  protected memoryTotal = signal(25);
  protected sessionDisabled = computed(() => this.promptSetService.activePromptSet()?.useSession === false);
  protected activePromptSetName = computed(() => this.promptSetService.activePromptSet()?.name ?? null);

  // Split-pane divider
  protected splitPercent = signal(40);
  private dragging = false;
  private containerWidth = 0;

  // Derived from the server message: true when Clementine DB is unavailable
  protected clementineUnavailable = computed(() =>
    this.suggestionsMessage()?.includes('local library is currently unavailable') === true
  );

  private fallbackTimer: ReturnType<typeof setTimeout> | null = null;

  constructor() {
    effect(() => {
      if (this.loading()) {
        this.loadingPhrase.start();
      } else {
        this.loadingPhrase.stop();
      }
    });
  }

  async ngOnInit(): Promise<void> {
    await this.promptSetService.init();

    const activePs = this.promptSetService.activePromptSet();
    if (activePs?.useSession === false) {
      this.memoryUsed.set(0);
      this.memoryTotal.set(0);
    } else {
      this.refreshMemory();
    }

    this.loadEnvSettings();
    try {
      const res = await fetch('/trylines.txt');
      const text = await res.text();
      const parsed = text
        .split('\n')
        .map(l => l.trim().replace(/^Try:\s*"/, '').replace(/"$/, '').trim())
        .filter(l => l.length > 0);
      if (parsed.length > 0) {
        this.tryLines.set(parsed);
        this.displayHint.set(parsed[Math.floor(Math.random() * parsed.length)]);
      }
    } catch {
      // hints stay empty if asset unavailable
    }

    if (activePs?.useSession !== false) {
      await this.hydrate();
    }
  }

  ngOnDestroy(): void {
    if (this.fallbackTimer !== null) clearTimeout(this.fallbackTimer);
  }

  // ── Divider drag ─────────────────────────────────────────────────────────────

  protected onDividerMousedown(event: MouseEvent): void {
    this.dragging = true;
    this.containerWidth = this.containerRef.nativeElement.getBoundingClientRect().width;
    event.preventDefault();
  }

  @HostListener('document:mousemove', ['$event'])
  onMouseMove(event: MouseEvent): void {
    if (!this.dragging || this.containerWidth === 0) return;
    const rect   = this.containerRef.nativeElement.getBoundingClientRect();
    const rawPct = ((event.clientX - rect.left) / this.containerWidth) * 100;
    const maxPct = ((this.containerWidth - ONE_CARD_MIN_PX) / this.containerWidth) * 100;
    this.splitPercent.set(Math.min(Math.max(rawPct, SPLIT_MIN_PCT), maxPct));
  }

  @HostListener('document:mouseup')
  onMouseUp(): void {
    this.dragging = false;
  }

  // ── Settings / memory / prompt sets ──────────────────────────────────────────

  private loadEnvSettings(): void {
    this.settingsService.getSettings().subscribe({
      next: resp => {
        const find = (key: string) =>
          resp.settings.find(s => s.key === key)?.value ?? 'false';
        this.useLocation.set(find('USE_USER_LOCATION') === 'true');
        this.useWeather.set(find('USE_CURRENT_WEATHER') === 'true');
        this.autoSwitchToDiscuss.set(find('AUTO_SWITCH_TO_DISCUSS_AFTER_RECOMMENDATIONS') === 'true');
      },
      error: () => {},
    });
  }

  protected refreshMemory(): void {
    if (this.sessionDisabled()) {
      this.memoryUsed.set(0);
      this.memoryTotal.set(0);
      return;
    }
    this.sessionService.getMemoryStatus().subscribe({
      next: s => {
        this.memoryUsed.set(s.used);
        this.memoryTotal.set(s.total);
      },
      error: () => {},
    });
  }

  protected bustMemory(): void {
    if (this.sessionDisabled()) return;
    if (!confirm('Clear all session memory? The AI will start fresh on your next question.')) return;
    this.sessionService.bustMemory().subscribe({
      next: () => {
        this.memoryUsed.set(0);
        this.refreshMemory();
      },
      error: () => {},
    });
  }

  protected async onPromptSetChange(name: string): Promise<void> {
    try {
      await firstValueFrom(this.promptSetService.setActive(name));
    } catch {
      return;
    }

    const ps = this.promptSetService.activePromptSet();

    // Clear current chat and suggestions regardless
    this.messages.set([]);
    this.suggestions.set([]);
    this.hasSuggestions.set(false);
    this.suggestionsError.set(false);
    this.suggestionsMessage.set(null);
    this.activeReplyId.set(null);
    this.mode.set('recommend');

    if (!ps || !ps.useSession) {
      this.memoryUsed.set(0);
      this.memoryTotal.set(0);
      return;
    }

    // Restore session for this prompt set
    this.refreshMemory();
    await this.hydrate();
  }

  // ── Dialogs ──────────────────────────────────────────────────────────────────

  protected openSettings(): void {
    this.dialog.open(SettingsModalComponent, {
      disableClose: false,
      autoFocus: false,
    }).afterClosed().subscribe(saved => {
      if (saved) {
        const stored = localStorage.getItem(PROVIDER_KEY) as Provider;
        if (stored) this.provider.set(stored);
        this.loadEnvSettings();
      }
    });
  }

  protected openDiary(): void {
    this.dialog.open(MusicalDiaryModalComponent, {
      disableClose: false,
      autoFocus: false,
      maxWidth: '96vw',
      data: { provider: this.provider() },
    });
  }

  // ── Requests ─────────────────────────────────────────────────────────────────

  protected onModeChange(next: ChatMode): void {
    this.mode.set(next);
  }

  protected onPromptSubmitted(text: string): void {
    this._executeRequest(text, 'normal', this.mode());
  }

  protected onMoodSelected(mood: Mood, msg: ChatMessage): void {
    if (mood === (msg.mood ?? 'normal')) return;
    if (this.loading()) return;
    // Re-run the turn in its original mode, not whatever the toggle shows now
    const requestMode: ChatMode = msg.mode ?? this.mode();
    this._executeRequest(msg.text, mood, requestMode);
  }

  /**
   * Sends a prompt and applies the Epic #66 FR-4 state-transition matrix:
   * a 'discuss' request never touches the right-hand panel; a 'recommend'
   * request keeps the current cards visible until a non-empty reply replaces them.
   */
  private _executeRequest(displayText: string, mood: Mood, requestMode: ChatMode): void {
    const isDiscuss = requestMode === 'discuss';
    this.messages.update(msgs => [
      ...msgs,
      { role: 'user', text: displayText, timestamp: new Date(), mood, mode: requestMode },
    ]);

    this.loading.set(true);
    this.error.set(null);
    this.errorIsRateLimit.set(false);
    this.usedFallback.set(false);

    const hadSuggestions = this.hasSuggestions();
    if (!isDiscuss) {
      this.suggestionsLoading.set(true);
      this.suggestionsError.set(false);
      this.hasSuggestions.set(true);
    }

    const activeTracks = isDiscuss ? this.toActiveTracks(this.suggestions()) : null;
    const locationCtx   = this.useLocation() ? this.geoWeatherService.locationContext() : null;
    const weatherCtx    = this.useWeather()  ? this.geoWeatherService.weatherContext()  : null;
    const promptSetName = this.activePromptSetName();

    this.recommendationService
      .getRecommendations(
        displayText, this.provider(), mood, locationCtx, weatherCtx, promptSetName, requestMode, activeTracks,
      )
      .subscribe({
        next: response => {
          const showsTracks = !isDiscuss && response.suggestions.length > 0;
          this.messages.update(msgs => [
            ...msgs,
            {
              role: 'model',
              text: response.narrative,
              timestamp: new Date(),
              eventId: response.aiReplyEventId,
              hasSuggestions: showsTracks,
              mode: response.mode,
            },
          ]);

          if (!isDiscuss) {
            if (showsTracks) {
              this.activeReplyId.set(response.aiReplyEventId);
              this.suggestions.set(response.suggestions);
              this.suggestionsMessage.set(response.message);
              if (this.autoSwitchToDiscuss() && response.mode !== 'discuss') this.mode.set('discuss');
            } else {
              this.hasSuggestions.set(hadSuggestions);
            }
            this.suggestionsLoading.set(false);
          }

          this.loading.set(false);
          this.refreshMemory();

          if (response.usedFallback) {
            this.usedFallback.set(true);
            if (this.fallbackTimer !== null) clearTimeout(this.fallbackTimer);
            this.fallbackTimer = setTimeout(() => this.usedFallback.set(false), 8000);
          }
        },
        error: err => {
          this.errorIsRateLimit.set(err.status === 429);
          this.error.set(err.error?.error ?? 'Something went wrong. Please try again.');
          this.loading.set(false);
          if (!isDiscuss) {
            this.suggestionsError.set(true);
            this.suggestionsLoading.set(false);
          }
        },
      });
  }

  /** Maps the displayed cards to the Discuss-mode context payload; null when no cards are shown. */
  private toActiveTracks(tracks: TrackSuggestion[]): ActiveTrack[] | null {
    if (tracks.length === 0) return null;
    return tracks.map(t => ({ title: t.title, artist: t.artist, album: t.album ?? null }));
  }

  protected activateReply(eventId: number): void {
    if (this.activeReplyId() === eventId) return;
    this.activeReplyId.set(eventId);
    this.hasSuggestions.set(true);
    this.suggestionsLoading.set(true);
    this.suggestionsError.set(false);

    this.sessionService.getEnrichedSuggestions(eventId).subscribe({
      next: enriched => {
        if (this.activeReplyId() !== eventId) return;
        this.suggestions.set(enriched.suggestions);
        this.suggestionsMessage.set(enriched.message);
        this.suggestionsLoading.set(false);
      },
      error: () => {
        if (this.activeReplyId() !== eventId) return;
        this.suggestionsLoading.set(false);
        this.suggestionsError.set(true);
      },
    });

    this.sessionService.setActiveReply(eventId).subscribe({ error: () => {} });
  }

  private async hydrate(): Promise<void> {
    try {
      const history = await firstValueFrom(this.sessionService.getHistory());
      if (history.turns.length === 0) return;

      this.messages.set(history.turns.map(t => ({
        role: t.role,
        text: t.text,
        timestamp: new Date(t.timestamp),
        eventId: t.eventId,
        hasSuggestions: t.hasSuggestions,
        mood: (t.mood ?? 'normal') as Mood,
        mode: t.mode,
      })));

      this.activeReplyId.set(history.activeReplyId);

      if (history.activeReplyId != null) {
        this.hasSuggestions.set(true);
        this.suggestionsLoading.set(true);
        this.sessionService.getEnrichedSuggestions(history.activeReplyId).subscribe({
          next: enriched => {
            this.suggestions.set(enriched.suggestions);
            this.suggestionsMessage.set(enriched.message);
            this.suggestionsLoading.set(false);
          },
          error: () => { this.suggestionsLoading.set(false); },
        });
      }
    } catch {
      // silently fail — app works without history
    }
  }
}
