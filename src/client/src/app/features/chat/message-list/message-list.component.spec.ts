import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { provideAnimationsAsync } from '@angular/platform-browser/animations/async';
import { By } from '@angular/platform-browser';
import { MessageListComponent } from './message-list.component';
import { MoodPickerComponent } from '../mood-picker/mood-picker.component';
import type { ChatMessage } from '../models/chat-message.model';
import type { Mood } from '../../../core/models/mood';

// ── ResizeObserver stub ──────────────────────────────────────────────────────

class FakeResizeObserver {
  static instances: FakeResizeObserver[] = [];
  readonly observe = vi.fn();
  readonly unobserve = vi.fn();
  readonly disconnect = vi.fn();
  constructor(private readonly callback: ResizeObserverCallback) {
    FakeResizeObserver.instances.push(this);
  }
  trigger(): void {
    this.callback([], this as unknown as ResizeObserver);
  }
}

// ── Layout stubs (jsdom has no layout engine) ────────────────────────────────

const LIST_SCROLL_HEIGHT = 4321;
let bubbleHeights: Record<number, number> = {};

function stubScrollHeight(): void {
  vi.spyOn(Element.prototype, 'scrollHeight', 'get').mockImplementation(function (this: Element) {
    if (this.classList.contains('message-list')) return LIST_SCROLL_HEIGHT;
    const idx = (this as HTMLElement).dataset?.['msgIndex'];
    if (idx !== undefined) return bubbleHeights[Number(idx)] ?? 50;
    return 0;
  });
}

const originalInnerHeight = window.innerHeight;
function setInnerHeight(h: number): void {
  Object.defineProperty(window, 'innerHeight', { configurable: true, writable: true, value: h });
}

// ── Fixtures ─────────────────────────────────────────────────────────────────

const user = (text: string, extra: Partial<ChatMessage> = {}): ChatMessage =>
  ({ role: 'user', text, timestamp: new Date(), ...extra });
const model = (text: string, extra: Partial<ChatMessage> = {}): ChatMessage =>
  ({ role: 'model', text, timestamp: new Date(), ...extra });

/** [0] user, [1] model (tall candidate), [2] user, [3] model */
function conversation(): ChatMessage[] {
  return [
    user('first question'),
    model('long answer', { eventId: 10, hasSuggestions: true }),
    user('second question'),
    model('short answer', { eventId: 11, hasSuggestions: true }),
  ];
}

interface ListInputs {
  messages: ChatMessage[];
  loading: boolean;
  loadingPhrase: string;
  retryNotice: string | null;
  error: string | null;
  errorIsRateLimit: boolean;
  activeReplyId: number | null;
  displayHint: string;
}

const DEFAULTS: ListInputs = {
  messages: [],
  loading: false,
  loadingPhrase: 'Holding the note',
  retryNotice: null,
  error: null,
  errorIsRateLimit: false,
  activeReplyId: null,
  displayHint: '',
};

describe('MessageListComponent', () => {
  let fixture: ComponentFixture<MessageListComponent>;
  let el: HTMLElement;

  beforeEach(() => {
    FakeResizeObserver.instances = [];
    vi.stubGlobal('ResizeObserver', FakeResizeObserver);
    bubbleHeights = {};
    setInnerHeight(1000); // truncation threshold = 500
    stubScrollHeight();
  });

  afterEach(() => {
    fixture?.destroy();
    vi.useRealTimers();
    vi.unstubAllGlobals();
    vi.restoreAllMocks();
    setInnerHeight(originalInnerHeight);
  });

  async function settle(): Promise<void> {
    for (let i = 0; i < 3; i++) {
      fixture.detectChanges();
      await fixture.whenStable();
      await Promise.resolve();
    }
    fixture.detectChanges();
  }

  async function setup(overrides: Partial<ListInputs> = {}): Promise<void> {
    await TestBed.configureTestingModule({
      imports: [MessageListComponent],
      providers: [provideZonelessChangeDetection(), provideAnimationsAsync('noop')],
    }).compileComponents();

    fixture = TestBed.createComponent(MessageListComponent);
    const inputs = { ...DEFAULTS, ...overrides };
    for (const [key, value] of Object.entries(inputs)) {
      fixture.componentRef.setInput(key, value);
    }
    await settle();
    el = fixture.nativeElement;
  }

  async function update(overrides: Partial<ListInputs>): Promise<void> {
    for (const [key, value] of Object.entries(overrides)) {
      fixture.componentRef.setInput(key, value);
    }
    await settle();
  }

  const list = () => el.querySelector('.message-list') as HTMLElement;
  const modelGroups = () => Array.from(el.querySelectorAll<HTMLElement>('.model-msg-group'));
  const toggleIn = (group: HTMLElement) => group.querySelector<HTMLButtonElement>('.show-more-btn');
  const bubbleIn = (group: HTMLElement) => group.querySelector<HTMLElement>('.message-bubble')!;
  const cmp = () => fixture.componentInstance as any;

  // ── Empty state ─────────────────────────────────────────────────────────────

  describe('empty state', () => {
    it('shows logo and prompt when there are no messages and not loading', async () => {
      await setup();
      const empty = el.querySelector('.empty-state');
      expect(empty).not.toBeNull();
      expect(empty!.querySelector('img.empty-logo')!.getAttribute('src')).toBe('logo.png');
      expect(empty!.querySelector('.empty-prompt')!.textContent!.trim())
        .toBe('What does your mind sound like today?');
    });

    it('omits the hint when displayHint is empty', async () => {
      await setup({ displayHint: '' });
      expect(el.querySelector('.empty-hint')).toBeNull();
    });

    it('shows the hint when displayHint is set', async () => {
      await setup({ displayHint: 'Something for a rainy Sunday' });
      expect(el.querySelector('.empty-hint')!.textContent!.trim()).toBe('Something for a rainy Sunday');
    });

    it('is hidden while loading even with no messages', async () => {
      await setup({ loading: true });
      expect(el.querySelector('.empty-state')).toBeNull();
    });

    it('is hidden when there are messages', async () => {
      await setup({ messages: [user('hi')] });
      expect(el.querySelector('.empty-state')).toBeNull();
    });
  });

  // ── Bubbles ─────────────────────────────────────────────────────────────────

  describe('message bubbles', () => {
    it('renders user and model messages with role classes', async () => {
      await setup({ messages: conversation() });
      expect(el.querySelectorAll('.message.message--user').length).toBe(2);
      expect(el.querySelectorAll('.message.message--model').length).toBe(2);
      expect(modelGroups().length).toBe(2);
      expect(el.querySelector('.message--user .message-bubble')!.textContent).toContain('first question');
    });

    it('renders model text through the boldMarkdown pipe', async () => {
      await setup({ messages: [model('Try **Blue in Green** tonight', { eventId: 1 })] });
      const strong = el.querySelector('.model-msg-group strong');
      expect(strong).not.toBeNull();
      expect(strong!.textContent).toBe('Blue in Green');
    });

    it('sets data-msg-index on model bubbles', async () => {
      await setup({ messages: conversation() });
      const indices = modelGroups().map(g => bubbleIn(g).getAttribute('data-msg-index'));
      expect(indices).toEqual(['1', '3']);
    });

    it('passes the message mood to the mood picker, defaulting to normal', async () => {
      await setup({ messages: [user('a'), user('b', { mood: 'poetic' })] });
      const pickers = fixture.debugElement.queryAll(By.directive(MoodPickerComponent));
      expect(pickers.length).toBe(2);
      expect((pickers[0].componentInstance as MoodPickerComponent).currentMood()).toBe('normal');
      expect((pickers[1].componentInstance as MoodPickerComponent).currentMood()).toBe('poetic');
      expect(pickers[0].nativeElement.classList).toContain('mood-badge');
    });

    it('emits moodSelected with the mood and the originating message', async () => {
      const msgs = [user('a'), user('b', { mood: 'poetic' })];
      await setup({ messages: msgs });
      const emitted: { mood: Mood; message: ChatMessage }[] = [];
      fixture.componentInstance.moodSelected.subscribe(v => emitted.push(v));

      const pickers = fixture.debugElement.queryAll(By.directive(MoodPickerComponent));
      (pickers[1].componentInstance as MoodPickerComponent).moodSelected.emit('noir');

      expect(emitted).toEqual([{ mood: 'noir', message: msgs[1] }]);
      expect(emitted[0].message).toBe(msgs[1]);
    });
  });

  // ── Active reply / rewind ──────────────────────────────────────────────────

  describe('active reply and rewind', () => {
    const rewindMessages = (): ChatMessage[] => [
      model('active', { eventId: 10, hasSuggestions: true }),
      model('inactive', { eventId: 11, hasSuggestions: true }),
      model('no suggestions', { eventId: 12, hasSuggestions: false }),
      model('no event id', { hasSuggestions: true }),
    ];

    it('marks only the active reply bubble with --active', async () => {
      await setup({ messages: rewindMessages(), activeReplyId: 10 });
      const bubbles = modelGroups().map(bubbleIn);
      expect(bubbles.map(b => b.classList.contains('message-bubble--active')))
        .toEqual([true, false, false, false]);
    });

    it('does not mark a bubble without eventId as active when activeReplyId is null', async () => {
      await setup({ messages: [model('no event id', { hasSuggestions: true })], activeReplyId: null });
      expect(bubbleIn(modelGroups()[0]).classList).not.toContain('message-bubble--active');
    });

    it('shows rewind only for non-active replies with suggestions and an eventId', async () => {
      await setup({ messages: rewindMessages(), activeReplyId: 10 });
      const groups = modelGroups();
      expect(groups.map(g => !!g.querySelector('.rewind-btn'))).toEqual([false, true, false, false]);
      expect(groups.map(g => bubbleIn(g).classList.contains('message-bubble--has-rewind')))
        .toEqual([false, true, false, false]);
      const btn = groups[1].querySelector('.rewind-btn')!;
      expect(btn.getAttribute('aria-label')).toBe('Show suggestions for this reply');
      expect(btn.querySelector('mat-icon')!.textContent!.trim()).toBe('history');
    });

    it('emits activateReply with the eventId when rewind is clicked', async () => {
      await setup({ messages: rewindMessages(), activeReplyId: 10 });
      const emitted: number[] = [];
      fixture.componentInstance.activateReply.subscribe(v => emitted.push(v));
      (modelGroups()[1].querySelector('.rewind-btn') as HTMLButtonElement).click();
      expect(emitted).toEqual([11]);
    });

    it('moves the rewind button when activeReplyId changes', async () => {
      await setup({ messages: rewindMessages(), activeReplyId: 10 });
      await update({ activeReplyId: 11 });
      const groups = modelGroups();
      expect(groups.map(g => !!g.querySelector('.rewind-btn'))).toEqual([true, false, false, false]);
    });

    describe('canRewind truth table', () => {
      const hasRewind = (g: HTMLElement) => ({
        btn: !!g.querySelector('.rewind-btn'),
        cls: bubbleIn(g).classList.contains('message-bubble--has-rewind'),
      });

      it('shows rewind when all conditions hold (explicit recommend mode)', async () => {
        await setup({
          messages: [model('r', { eventId: 5, hasSuggestions: true, mode: 'recommend' })],
          activeReplyId: 99,
        });
        expect(hasRewind(modelGroups()[0])).toEqual({ btn: true, cls: true });
      });

      const negatives: [string, ChatMessage, number | null][] = [
        ['hasSuggestions is false', model('x', { eventId: 5, hasSuggestions: false, mode: 'recommend' }), 99],
        ['hasSuggestions is undefined', model('x', { eventId: 5, mode: 'recommend' }), 99],
        ['mode is discuss even with suggestions', model('x', { eventId: 5, hasSuggestions: true, mode: 'discuss' }), 99],
        ['eventId is undefined', model('x', { hasSuggestions: true, mode: 'recommend' }), 99],
        ['eventId is the active reply', model('x', { eventId: 5, hasSuggestions: true, mode: 'recommend' }), 5],
      ];

      for (const [label, msg, activeReplyId] of negatives) {
        it(`hides rewind when ${label}`, async () => {
          await setup({ messages: [msg], activeReplyId });
          expect(hasRewind(modelGroups()[0])).toEqual({ btn: false, cls: false });
        });
      }

      it('still emits activateReply when rewind is clicked on a recommend reply', async () => {
        await setup({
          messages: [
            model('d', { eventId: 4, hasSuggestions: true, mode: 'discuss' }),
            model('r', { eventId: 7, hasSuggestions: true, mode: 'recommend' }),
          ],
          activeReplyId: null,
        });
        const emitted: number[] = [];
        fixture.componentInstance.activateReply.subscribe(v => emitted.push(v));
        expect(modelGroups()[0].querySelector('.rewind-btn')).toBeNull();
        (modelGroups()[1].querySelector('.rewind-btn') as HTMLButtonElement).click();
        expect(emitted).toEqual([7]);
      });
    });
  });

  // ── Mode badges ─────────────────────────────────────────────────────────────

  describe('mode badges', () => {
    const badgeIn = (g: HTMLElement) => bubbleIn(g).querySelector<HTMLElement>('.mode-badge');

    it('shows a Recommend badge for mode recommend', async () => {
      await setup({ messages: [model('r', { mode: 'recommend' })] });
      const badge = badgeIn(modelGroups()[0])!;
      expect(badge.classList).toContain('mode-badge--recommend');
      expect(badge.classList).not.toContain('mode-badge--discuss');
      expect(badge.textContent!.trim()).toBe('Recommend');
    });

    it('shows a Discuss badge for mode discuss', async () => {
      await setup({ messages: [model('d', { mode: 'discuss' })] });
      const badge = badgeIn(modelGroups()[0])!;
      expect(badge.classList).toContain('mode-badge--discuss');
      expect(badge.classList).not.toContain('mode-badge--recommend');
      expect(badge.textContent!.trim()).toBe('Discuss');
    });

    it('defaults to the Recommend badge when mode is undefined', async () => {
      await setup({ messages: [model('legacy')] });
      const badge = badgeIn(modelGroups()[0])!;
      expect(badge.classList).toContain('mode-badge--recommend');
      expect(badge.textContent!.trim()).toBe('Recommend');
    });

    it('places the badge as the first child of the model bubble', async () => {
      await setup({ messages: [model('r', { mode: 'discuss', eventId: 1, hasSuggestions: true })] });
      expect(bubbleIn(modelGroups()[0]).firstElementChild!.classList).toContain('mode-badge');
    });

    it('renders exactly one badge per model bubble and none on user bubbles', async () => {
      await setup({
        messages: [user('q', { mode: 'discuss' }), model('a', { mode: 'discuss' }), user('q2'), model('b')],
      });
      expect(el.querySelectorAll('.message--user .mode-badge').length).toBe(0);
      expect(el.querySelectorAll('.message--model .mode-badge').length).toBe(2);
      expect(el.querySelectorAll('.message--user .mood-badge').length).toBe(2);
    });
  });

  // ── Timestamps ──────────────────────────────────────────────────────────────

  describe('timestamps', () => {
    it('formats same-day as HH:mm and other days as DD/MM/YYYY HH:mm (zero-padded)', async () => {
      vi.useFakeTimers({ toFake: ['Date'] });
      vi.setSystemTime(new Date(2026, 10, 30, 14, 5));

      await setup({
        messages: [
          user('today', { timestamp: new Date(2026, 10, 30, 9, 7) }),
          model('earlier', { timestamp: new Date(2026, 0, 3, 8, 4), eventId: 1 }),
        ],
      });

      const times = Array.from(el.querySelectorAll('.message-time')).map(t => t.textContent!.trim());
      expect(times).toEqual(['09:07', '03/01/2026 08:04']);
    });

    it('uses the full date for yesterday even at the same clock time', async () => {
      vi.useFakeTimers({ toFake: ['Date'] });
      vi.setSystemTime(new Date(2026, 10, 30, 14, 5));

      await setup({ messages: [user('yesterday', { timestamp: new Date(2026, 10, 29, 14, 5) })] });

      expect(el.querySelector('.message-time')!.textContent!.trim()).toBe('29/11/2026 14:05');
    });
  });

  // ── Loading bubble ──────────────────────────────────────────────────────────

  describe('loading bubble', () => {
    it('is absent when not loading', async () => {
      await setup({ messages: [user('a')] });
      expect(el.querySelector('.message-bubble--loading')).toBeNull();
    });

    it('shows phrase with status role and no retry notice by default', async () => {
      await setup({ messages: [user('a')], loading: true, loadingPhrase: 'Floating in reverb' });
      const bubble = el.querySelector('.message-bubble--loading')!;
      expect(bubble.getAttribute('role')).toBe('status');
      expect(bubble.getAttribute('aria-live')).toBe('polite');
      expect(bubble.querySelector('.loading-row .loading-icon')!.textContent!.trim()).toBe('music_note');
      expect(bubble.querySelector('.loading-phrase')!.textContent!.trim()).toBe('Floating in reverb');
      expect(bubble.querySelector('.retry-notice')).toBeNull();
    });

    it('shows the retry notice when provided', async () => {
      await setup({
        messages: [user('a')],
        loading: true,
        retryNotice: 'The AI is a bit busy right now… retrying (1/4)',
      });
      expect(el.querySelector('.message-bubble--loading .retry-notice')!.textContent!.trim())
        .toBe('The AI is a bit busy right now… retrying (1/4)');
    });
  });

  // ── Error banner ────────────────────────────────────────────────────────────

  describe('error banner', () => {
    it('is absent when error is null', async () => {
      await setup({ messages: [user('a')] });
      expect(el.querySelector('.error-banner')).toBeNull();
    });

    it('renders a normal error with error_outline icon', async () => {
      await setup({ messages: [user('a')], error: 'Something went wrong. Please try again.' });
      const banner = el.querySelector('.error-banner')!;
      expect(banner.getAttribute('role')).toBe('alert');
      expect(banner.classList).not.toContain('error-banner--rate-limit');
      expect(banner.querySelector('mat-icon')!.textContent!.trim()).toBe('error_outline');
      expect(banner.textContent).toContain('Something went wrong. Please try again.');
    });

    it('renders a rate-limit error with schedule icon and modifier class', async () => {
      await setup({ messages: [user('a')], error: 'Slow down', errorIsRateLimit: true });
      const banner = el.querySelector('.error-banner')!;
      expect(banner.classList).toContain('error-banner--rate-limit');
      expect(banner.querySelector('mat-icon')!.textContent!.trim()).toBe('schedule');
    });
  });

  // ── Auto-scroll ─────────────────────────────────────────────────────────────

  describe('auto-scroll', () => {
    it('scrolls .message-list to its scrollHeight when a new message arrives', async () => {
      const msgs = [user('a')];
      await setup({ messages: msgs });
      list().scrollTop = 0;
      await update({ messages: [...msgs, model('b', { eventId: 1 })] });
      expect(list().scrollTop).toBe(LIST_SCROLL_HEIGHT);
    });

    it('scrolls .message-list to its scrollHeight when loading becomes true', async () => {
      await setup({ messages: [user('a')] });
      list().scrollTop = 0;
      await update({ loading: true });
      expect(list().scrollTop).toBe(LIST_SCROLL_HEIGHT);
    });

    it('does not scroll when an unrelated input changes', async () => {
      await setup({ messages: [user('a')] });
      list().scrollTop = 0;
      await update({ displayHint: 'something else' });
      expect(list().scrollTop).toBe(0);
    });
  });

  // ── Show More / Show Less ───────────────────────────────────────────────────

  describe('truncation', () => {
    it('observes .message-list with a ResizeObserver', async () => {
      await setup({ messages: conversation() });
      expect(FakeResizeObserver.instances.length).toBe(1);
      expect(FakeResizeObserver.instances[0].observe).toHaveBeenCalledWith(list());
    });

    it('truncates model bubbles taller than half the viewport', async () => {
      bubbleHeights = { 1: 800, 3: 100 };
      await setup({ messages: conversation() });

      const [tall, short] = modelGroups();
      expect(bubbleIn(tall).classList).toContain('message-bubble--clamped');
      expect(toggleIn(tall)!.textContent!.trim()).toBe('Show More...');
      expect(bubbleIn(short).classList).not.toContain('message-bubble--clamped');
      expect(toggleIn(short)).toBeNull();
      expect([...cmp().truncatedBubbles()]).toEqual([1]);
    });

    it('does not truncate a bubble exactly at the threshold', async () => {
      bubbleHeights = { 1: 500 };
      await setup({ messages: conversation() });
      expect(toggleIn(modelGroups()[0])).toBeNull();
      expect(cmp().truncatedBubbles().size).toBe(0);
    });

    it('toggles between Show More... and Show Less', async () => {
      bubbleHeights = { 1: 800 };
      await setup({ messages: conversation() });
      const group = modelGroups()[0];

      toggleIn(group)!.click();
      await settle();
      expect(toggleIn(group)!.textContent!.trim()).toBe('Show Less');
      expect(bubbleIn(group).classList).not.toContain('message-bubble--clamped');
      expect(cmp().expandedBubbles().has(1)).toBe(true);

      toggleIn(group)!.click();
      await settle();
      expect(toggleIn(group)!.textContent!.trim()).toBe('Show More...');
      expect(bubbleIn(group).classList).toContain('message-bubble--clamped');
      expect(cmp().expandedBubbles().has(1)).toBe(false);
    });

    it('recomputes truncation when the ResizeObserver fires', async () => {
      bubbleHeights = { 1: 400 };
      await setup({ messages: conversation() });
      expect(toggleIn(modelGroups()[0])).toBeNull();

      setInnerHeight(600); // threshold 300 → 400 now exceeds it
      FakeResizeObserver.instances[0].trigger();
      await settle();
      expect(toggleIn(modelGroups()[0])!.textContent!.trim()).toBe('Show More...');

      // Firing again with no change keeps the same state
      const before = cmp().truncatedBubbles();
      FakeResizeObserver.instances[0].trigger();
      await settle();
      expect(cmp().truncatedBubbles()).toBe(before);

      setInnerHeight(1000); // threshold 500 → no longer exceeds
      FakeResizeObserver.instances[0].trigger();
      await settle();
      expect(toggleIn(modelGroups()[0])).toBeNull();
    });

    it('replaces the truncated set when its contents change but its size does not', async () => {
      bubbleHeights = { 1: 600 };
      const msgs = [user('q1'), model('answer A', { eventId: 1 })];
      await setup({ messages: msgs });
      const before = cmp().truncatedBubbles();
      expect([...before]).toEqual([1]);

      // Viewport grows (threshold 650) without the observer firing, then a taller bubble B arrives.
      setInnerHeight(1300);
      bubbleHeights = { 1: 600, 3: 700 };
      await update({ messages: [...msgs, user('q2'), model('answer B', { eventId: 2 })] });

      const after = cmp().truncatedBubbles();
      expect(after).not.toBe(before);
      expect([...after]).toEqual([3]);
      const [groupA, groupB] = modelGroups();
      expect(toggleIn(groupA)).toBeNull();
      expect(toggleIn(groupB)!.textContent!.trim()).toBe('Show More...');
    });

    it('keeps expanded state when a message is appended', async () => {
      bubbleHeights = { 1: 800 };
      const msgs = conversation();
      await setup({ messages: msgs });
      toggleIn(modelGroups()[0])!.click();
      await settle();

      await update({ messages: [...msgs, user('third question')] });
      expect(toggleIn(modelGroups()[0])!.textContent!.trim()).toBe('Show Less');
      expect(cmp().truncatedBubbles().has(1)).toBe(true);
      expect(cmp().expandedBubbles().has(1)).toBe(true);
    });

    it('resets truncation, expansion and cached heights when messages are cleared', async () => {
      bubbleHeights = { 1: 800 };
      await setup({ messages: conversation() });
      toggleIn(modelGroups()[0])!.click();
      await settle();

      await update({ messages: [] });
      expect(cmp().truncatedBubbles().size).toBe(0);
      expect(cmp().expandedBubbles().size).toBe(0);

      // Cached heights were dropped: new bubble at same index is re-measured
      bubbleHeights = { 1: 100 };
      await update({ messages: conversation() });
      expect(toggleIn(modelGroups()[0])).toBeNull();
      expect(cmp().truncatedBubbles().size).toBe(0);
    });

    it('resets truncation, expansion and cached heights when the list is replaced', async () => {
      bubbleHeights = { 1: 800 };
      await setup({ messages: conversation() });
      toggleIn(modelGroups()[0])!.click();
      await settle();

      bubbleHeights = { 1: 100 };
      await update({ messages: conversation() }); // fresh objects, not an extension
      expect(cmp().expandedBubbles().size).toBe(0);
      expect(cmp().truncatedBubbles().size).toBe(0);
      expect(toggleIn(modelGroups()[0])).toBeNull();
    });

    it('disconnects the ResizeObserver on destroy', async () => {
      await setup({ messages: conversation() });
      const ro = FakeResizeObserver.instances[0];
      expect(ro.disconnect).not.toHaveBeenCalled();
      fixture.destroy();
      expect(ro.disconnect).toHaveBeenCalledTimes(1);
    });

    it('still renders and measures when ResizeObserver is unavailable', async () => {
      vi.stubGlobal('ResizeObserver', undefined);
      bubbleHeights = { 1: 800 };
      await setup({ messages: conversation() });

      expect(FakeResizeObserver.instances.length).toBe(0);
      expect(toggleIn(modelGroups()[0])!.textContent!.trim()).toBe('Show More...');
      expect(() => fixture.destroy()).not.toThrow();
    });
  });
});
