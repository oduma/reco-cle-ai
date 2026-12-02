import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { provideAnimationsAsync } from '@angular/platform-browser/animations/async';
import { PromptInputComponent } from './prompt-input.component';
import { ChatMode } from '../../../core/models/chat-mode';

describe('PromptInputComponent', () => {
  let fixture: ComponentFixture<PromptInputComponent>;
  let el: HTMLElement;
  let emitted: string[];

  async function configure(): Promise<void> {
    await TestBed.configureTestingModule({
      imports: [PromptInputComponent],
      providers: [provideZonelessChangeDetection(), provideAnimationsAsync('noop')],
    }).compileComponents();
  }

  function create(inputs: { loading?: boolean; tryLines?: string[] } = {}): void {
    fixture = TestBed.createComponent(PromptInputComponent);
    fixture.componentRef.setInput('loading', inputs.loading ?? false);
    fixture.componentRef.setInput('tryLines', inputs.tryLines ?? []);
    emitted = [];
    fixture.componentInstance.promptSubmitted.subscribe(v => emitted.push(v));
    el = fixture.nativeElement;
  }

  async function setup(inputs: { loading?: boolean; tryLines?: string[] } = {}): Promise<void> {
    await configure();
    create(inputs);
    fixture.detectChanges();
    await fixture.whenStable();
  }

  async function render(): Promise<void> {
    fixture.detectChanges();
    await fixture.whenStable();
  }

  const input = () => el.querySelector<HTMLInputElement>('input')!;
  const sendBtn = () => el.querySelector<HTMLButtonElement>('button[aria-label="Send message"]')!;
  const bulbBtn = () => el.querySelector<HTMLButtonElement>('button[aria-label="Browse suggestions"]')!;
  const cmp = () => fixture.componentInstance as any;

  async function type(value: string): Promise<void> {
    input().value = value;
    input().dispatchEvent(new Event('input'));
    await render();
  }

  async function key(k: string, opts: KeyboardEventInit = {}): Promise<KeyboardEvent> {
    const ev = new KeyboardEvent('keydown', { key: k, bubbles: true, cancelable: true, ...opts });
    input().dispatchEvent(ev);
    await render();
    return ev;
  }

  async function submit(value: string): Promise<void> {
    await type(value);
    await key('Enter');
  }

  afterEach(() => {
    vi.useRealTimers();
    vi.restoreAllMocks();
  });

  // ── Markup ──────────────────────────────────────────────────────────────────

  describe('markup', () => {
    it('renders the prompt input with placeholder and aria-label in an outlined form field', async () => {
      await setup();
      expect(input().getAttribute('placeholder')).toBe('Speak your mind if you want to hear me');
      expect(input().getAttribute('aria-label')).toBe('Music prompt');
      expect(el.querySelector('mat-form-field.prompt-field')).not.toBeNull();
      expect(el.querySelector('.mdc-text-field--outlined')).not.toBeNull();
    });

    it('renders the send FAB and lightbulb menu trigger', async () => {
      await setup();
      expect(sendBtn()).not.toBeNull();
      expect(sendBtn().querySelector('mat-icon')!.textContent!.trim()).toBe('send');
      expect(bulbBtn().classList).toContain('lightbulb-btn');
      expect(bulbBtn().querySelector('mat-icon')!.textContent!.trim()).toBe('lightbulb');
    });
  });

  // ── Mode toggle ─────────────────────────────────────────────────────────────

  describe('mode toggle', () => {
    let modes: ChatMode[];

    const group = () => el.querySelector<HTMLElement>('.mode-bar mat-button-toggle-group')!;
    const toggles = () => Array.from(el.querySelectorAll<HTMLElement>('.mode-bar mat-button-toggle'));
    const toggleBtn = (label: string) =>
      toggles().find(t => t.textContent!.trim() === label)!.querySelector<HTMLButtonElement>('button')!;

    async function setupMode(mode?: ChatMode, loading = false): Promise<void> {
      await configure();
      create({ loading });
      if (mode) fixture.componentRef.setInput('mode', mode);
      modes = [];
      fixture.componentInstance.modeChange.subscribe(v => modes.push(v));
      await render();
    }

    it('renders an accessible toggle group above the input row with Discuss then Recommend', async () => {
      await setupMode();
      expect(group()).not.toBeNull();
      expect(group().getAttribute('aria-label')).toBe('Chat mode');
      expect(toggles().map(t => t.textContent!.trim())).toEqual(['Discuss', 'Recommend']);
      const area = el.querySelector('.input-area')!;
      expect(area.firstElementChild!.classList).toContain('mode-bar');
      expect(area.querySelector('.mode-bar + .input-row')).not.toBeNull();
    });

    it('selects Recommend by default', async () => {
      await setupMode();
      expect(toggleBtn('Recommend').getAttribute('aria-checked')).toBe('true');
      expect(toggleBtn('Discuss').getAttribute('aria-checked')).toBe('false');
    });

    it('reflects the discuss mode input', async () => {
      await setupMode('discuss');
      expect(toggleBtn('Discuss').getAttribute('aria-checked')).toBe('true');
      expect(toggleBtn('Recommend').getAttribute('aria-checked')).toBe('false');
    });

    it('emits discuss when Discuss is clicked in recommend mode', async () => {
      await setupMode();
      toggleBtn('Discuss').click();
      await render();
      expect(modes).toEqual(['discuss']);
    });

    it('emits recommend when Recommend is clicked in discuss mode', async () => {
      await setupMode('discuss');
      toggleBtn('Recommend').click();
      await render();
      expect(modes).toEqual(['recommend']);
    });

    it('emits nothing when the selected value equals the current mode', async () => {
      await setupMode('discuss');
      cmp().onModeChange({ value: 'discuss' });
      expect(modes).toEqual([]);
    });

    it('emits nothing for an invalid value', async () => {
      await setupMode();
      cmp().onModeChange({ value: 'shout' });
      cmp().onModeChange({ value: undefined });
      expect(modes).toEqual([]);
    });

    it('disables the toggle group while loading', async () => {
      await setupMode(undefined, true);
      expect(toggleBtn('Discuss').disabled).toBe(true);
      expect(toggleBtn('Recommend').disabled).toBe(true);
      fixture.componentRef.setInput('loading', false);
      await render();
      expect(toggleBtn('Discuss').disabled).toBe(false);
    });

    it('switches the placeholder by mode', async () => {
      await setupMode();
      expect(input().getAttribute('placeholder')).toBe('Speak your mind if you want to hear me');
      fixture.componentRef.setInput('mode', 'discuss');
      await render();
      expect(input().getAttribute('placeholder')).toBe('Ask about these tracks or chat about music…');
      fixture.componentRef.setInput('mode', 'recommend');
      await render();
      expect(input().getAttribute('placeholder')).toBe('Speak your mind if you want to hear me');
    });
  });

  // ── Disabled states ─────────────────────────────────────────────────────────

  describe('disabled states', () => {
    it('disables send when the prompt is empty', async () => {
      await setup();
      expect(sendBtn().disabled).toBe(true);
    });

    it('disables send when the prompt is whitespace only', async () => {
      await setup();
      await type('    ');
      expect(sendBtn().disabled).toBe(true);
    });

    it('enables send when the prompt has text and not loading', async () => {
      await setup();
      await type('jazz');
      expect(sendBtn().disabled).toBe(false);
      expect(bulbBtn().disabled).toBe(false);
      expect(input().disabled).toBe(false);
    });

    it('disables input, send and lightbulb while loading', async () => {
      await setup();
      await type('jazz');
      fixture.componentRef.setInput('loading', true);
      await render();
      expect(input().disabled).toBe(true);
      expect(sendBtn().disabled).toBe(true);
      expect(bulbBtn().disabled).toBe(true);
    });
  });

  // ── Submit ──────────────────────────────────────────────────────────────────

  describe('submit', () => {
    it('emits the trimmed prompt and clears the input when send is clicked', async () => {
      await setup();
      await type('  late night jazz  ');
      sendBtn().click();
      await render();
      expect(emitted).toEqual(['late night jazz']);
      expect(input().value).toBe('');
      expect(cmp().prompt()).toBe('');
    });

    it('submits on Enter and prevents the default newline', async () => {
      await setup();
      await type('ambient');
      const ev = await key('Enter');
      expect(ev.defaultPrevented).toBe(true);
      expect(emitted).toEqual(['ambient']);
      expect(input().value).toBe('');
    });

    it('does not submit on Shift+Enter', async () => {
      await setup();
      await type('ambient');
      const ev = await key('Enter', { shiftKey: true });
      expect(ev.defaultPrevented).toBe(false);
      expect(emitted).toEqual([]);
      expect(input().value).toBe('ambient');
    });

    it('ignores a blank prompt', async () => {
      await setup();
      await type('   ');
      await key('Enter');
      expect(emitted).toEqual([]);
      expect(cmp().promptHistory).toEqual([]);
    });

    it('ignores submission while loading', async () => {
      await setup();
      await type('jazz');
      fixture.componentRef.setInput('loading', true);
      await render();
      cmp().send();
      await key('Enter');
      expect(emitted).toEqual([]);
      expect(cmp().promptHistory).toEqual([]);
    });

    it('records history and resets historyIndex/currentDraft on submit', async () => {
      await setup();
      await submit('one');
      await type('draft');
      await key('ArrowUp');
      expect(cmp().historyIndex).toBe(0);
      expect(cmp().currentDraft).toBe('draft');

      await key('Enter'); // submits recalled 'one'
      expect(emitted).toEqual(['one', 'one']);
      expect(cmp().historyIndex).toBe(-1);
      expect(cmp().currentDraft).toBe('');
    });

    it('does not push a duplicate of the last history entry', async () => {
      await setup();
      await submit('a');
      await submit('a');
      expect(cmp().promptHistory).toEqual(['a']);
      expect(emitted).toEqual(['a', 'a']);
    });

    it('allows a repeat that is not the last entry', async () => {
      await setup();
      await submit('a');
      await submit('b');
      await submit('a');
      expect(cmp().promptHistory).toEqual(['a', 'b', 'a']);
    });

    it('caps history at 50 entries, evicting the oldest', async () => {
      await setup();
      for (let i = 0; i < 50; i++) await submit(`p${i}`);
      expect(cmp().promptHistory.length).toBe(50);
      expect(cmp().promptHistory[0]).toBe('p0');

      await submit('p50');
      expect(cmp().promptHistory.length).toBe(50);
      expect(cmp().promptHistory[0]).toBe('p1');
      expect(cmp().promptHistory[49]).toBe('p50');
    });
  });

  // ── History navigation ──────────────────────────────────────────────────────

  describe('history navigation', () => {
    async function withHistory(): Promise<void> {
      await setup();
      await submit('a');
      await submit('b');
      await submit('c');
    }

    it('ArrowUp is a no-op when history is empty', async () => {
      await setup();
      await type('draft');
      const ev = await key('ArrowUp');
      expect(ev.defaultPrevented).toBe(false);
      expect(input().value).toBe('draft');
      expect(cmp().historyIndex).toBe(-1);
    });

    it('ArrowUp snapshots the draft and walks back, clamping at the oldest entry', async () => {
      await withHistory();
      await type('my draft');

      let ev = await key('ArrowUp');
      expect(ev.defaultPrevented).toBe(true);
      expect(input().value).toBe('c');
      expect(cmp().historyIndex).toBe(2);
      expect(cmp().currentDraft).toBe('my draft');

      await key('ArrowUp');
      expect(input().value).toBe('b');
      await key('ArrowUp');
      expect(input().value).toBe('a');
      expect(cmp().historyIndex).toBe(0);

      ev = await key('ArrowUp');
      expect(ev.defaultPrevented).toBe(true);
      expect(input().value).toBe('a');
      expect(cmp().historyIndex).toBe(0);
      expect(cmp().currentDraft).toBe('my draft'); // not re-snapshotted
    });

    it('ArrowDown is a no-op when not navigating history', async () => {
      await withHistory();
      await type('draft');
      const ev = await key('ArrowDown');
      expect(ev.defaultPrevented).toBe(false);
      expect(input().value).toBe('draft');
      expect(cmp().historyIndex).toBe(-1);
    });

    it('ArrowDown walks forward and restores the draft past the newest entry', async () => {
      await withHistory();
      await type('my draft');
      await key('ArrowUp');
      await key('ArrowUp');
      await key('ArrowUp'); // at 'a'

      let ev = await key('ArrowDown');
      expect(ev.defaultPrevented).toBe(true);
      expect(input().value).toBe('b');
      expect(cmp().historyIndex).toBe(1);

      await key('ArrowDown');
      expect(input().value).toBe('c');
      expect(cmp().historyIndex).toBe(2);

      ev = await key('ArrowDown');
      expect(ev.defaultPrevented).toBe(true);
      expect(input().value).toBe('my draft');
      expect(cmp().historyIndex).toBe(-1);
    });

    it('typing resets historyIndex to -1', async () => {
      await withHistory();
      await key('ArrowUp');
      expect(cmp().historyIndex).toBe(2);
      await type('c edited');
      expect(cmp().historyIndex).toBe(-1);
      expect(cmp().prompt()).toBe('c edited');
    });

    it('ignores unrelated keys', async () => {
      await withHistory();
      await type('x');
      const ev = await key('a');
      expect(ev.defaultPrevented).toBe(false);
      expect(input().value).toBe('x');
      expect(emitted).toEqual(['a', 'b', 'c']);
    });
  });

  // ── Try-lines menu ──────────────────────────────────────────────────────────

  describe('try-lines menu', () => {
    const LINES = ['Something for a rainy Sunday', 'Songs that feel like neon'];

    async function openMenu(): Promise<HTMLButtonElement[]> {
      bulbBtn().click();
      await render();
      return Array.from(document.querySelectorAll<HTMLButtonElement>('.mat-mdc-menu-panel button[mat-menu-item], .mat-mdc-menu-panel .mat-mdc-menu-item'));
    }

    it('lists each try-line as a menu item', async () => {
      await setup({ tryLines: LINES });
      const items = await openMenu();
      expect(items.map(i => i.textContent!.trim())).toEqual(LINES);
    });

    it('submits the clicked try-line through the normal submit path', async () => {
      await setup({ tryLines: LINES });
      await type('half-typed');
      const items = await openMenu();
      items[1].click();
      await render();
      expect(emitted).toEqual(['Songs that feel like neon']);
      expect(cmp().promptHistory).toEqual(['Songs that feel like neon']);
      expect(cmp().historyIndex).toBe(-1);
      expect(input().value).toBe('');
    });

    it('renders no items when there are no try-lines', async () => {
      await setup({ tryLines: [] });
      const items = await openMenu();
      expect(items.length).toBe(0);
    });
  });

  // ── Auto-focus ──────────────────────────────────────────────────────────────

  describe('auto-focus', () => {
    it('focuses the input after view init, deferred via setTimeout(0)', async () => {
      await configure();
      vi.useFakeTimers();
      create();
      fixture.detectChanges();

      expect(document.activeElement).not.toBe(input());
      vi.advanceTimersByTime(0);
      expect(document.activeElement).toBe(input());
    });

    it('refocuses when loading goes true → false, but not on false → true', async () => {
      await configure();
      vi.useFakeTimers();
      create();
      fixture.detectChanges();
      vi.advanceTimersByTime(0);

      const focusSpy = vi.spyOn(input(), 'focus');

      fixture.componentRef.setInput('loading', true);
      fixture.detectChanges();
      vi.advanceTimersByTime(0);
      expect(focusSpy).not.toHaveBeenCalled();

      fixture.componentRef.setInput('loading', false);
      fixture.detectChanges();
      expect(focusSpy).not.toHaveBeenCalled(); // deferred
      vi.advanceTimersByTime(0);
      expect(focusSpy).toHaveBeenCalledTimes(1);
    });

    it('clears the pending focus timeout on destroy', async () => {
      await configure();
      vi.useFakeTimers();
      create();
      fixture.detectChanges();
      const focusSpy = vi.spyOn(input(), 'focus');

      fixture.destroy();
      vi.advanceTimersByTime(0);
      expect(focusSpy).not.toHaveBeenCalled();
    });

    it('does not throw on destroy when no focus is pending', async () => {
      await configure();
      vi.useFakeTimers();
      create();
      fixture.detectChanges();
      vi.advanceTimersByTime(0);
      expect(() => fixture.destroy()).not.toThrow();
    });
  });
});
