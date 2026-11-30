import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { provideAnimationsAsync } from '@angular/platform-browser/animations/async';
import { By } from '@angular/platform-browser';
import { MatSelect, MatSelectChange } from '@angular/material/select';
import { ChatHeaderComponent } from './chat-header.component';
import { PromptSet } from '../../../core/models/prompt-set.model';

const PROMPT_SETS: PromptSet[] = [
  { id: 1, name: 'Default', useSession: true, recommendationPrompt: 'p1' },
  { id: 2, name: 'Chill', useSession: false, recommendationPrompt: 'p2' },
];

interface HeaderInputs {
  locationLabel: string | null;
  promptSets: PromptSet[];
  activePromptSetName: string | null;
  memoryUsed: number;
  memoryTotal: number;
  sessionDisabled: boolean;
}

const DEFAULTS: HeaderInputs = {
  locationLabel: null,
  promptSets: [],
  activePromptSetName: null,
  memoryUsed: 5,
  memoryTotal: 25,
  sessionDisabled: false,
};

describe('ChatHeaderComponent', () => {
  let fixture: ComponentFixture<ChatHeaderComponent>;
  let el: HTMLElement;

  async function setup(overrides: Partial<HeaderInputs> = {}): Promise<void> {
    await TestBed.configureTestingModule({
      imports: [ChatHeaderComponent],
      providers: [provideZonelessChangeDetection(), provideAnimationsAsync('noop')],
    }).compileComponents();

    fixture = TestBed.createComponent(ChatHeaderComponent);
    const inputs = { ...DEFAULTS, ...overrides };
    for (const [key, value] of Object.entries(inputs)) {
      fixture.componentRef.setInput(key, value);
    }
    fixture.detectChanges();
    await fixture.whenStable();
    el = fixture.nativeElement;
  }

  async function update(overrides: Partial<HeaderInputs>): Promise<void> {
    for (const [key, value] of Object.entries(overrides)) {
      fixture.componentRef.setInput(key, value);
    }
    fixture.detectChanges();
    await fixture.whenStable();
  }

  const q = <T extends Element = HTMLElement>(sel: string) => el.querySelector(sel) as T | null;
  const memoryBar = () => q<HTMLElement>('.memory-bar')!;
  const bustBtn = () => q<HTMLButtonElement>('button.memory-bust-btn')!;
  const cmp = () => fixture.componentInstance as any;

  // ── Branding ────────────────────────────────────────────────────────────────

  it('renders the logo, title and tagline inside .chat-header', async () => {
    await setup();
    const header = q('header.chat-header');
    expect(header).not.toBeNull();
    const logo = q<HTMLImageElement>('img.header-logo')!;
    expect(logo.getAttribute('src')).toBe('logo.png');
    expect(logo.getAttribute('alt')).toBe('Reasonic');
    expect(q('.chat-title')!.textContent!.trim()).toBe('Reasonic');
    expect(q('.chat-tagline')!.textContent!.trim()).toBe('The music hiding in your mind');
  });

  // ── Location ────────────────────────────────────────────────────────────────

  it('shows the location icon and label when locationLabel is set', async () => {
    await setup({ locationLabel: 'Paris, France' });
    const loc = q('.location-display')!;
    expect(loc.getAttribute('aria-live')).toBe('polite');
    expect(loc.getAttribute('aria-label')).toBe('Current location');
    const icon = loc.querySelector('mat-icon')!;
    expect(icon.textContent!.trim()).toBe('location_on');
    expect(icon.getAttribute('aria-hidden')).toBe('true');
    expect(loc.querySelector('span')!.textContent!.trim()).toBe('Paris, France');
  });

  it('keeps the location container but omits icon and text when locationLabel is null', async () => {
    await setup({ locationLabel: null });
    const loc = q('.location-display');
    expect(loc).not.toBeNull();
    expect(loc!.querySelector('mat-icon')).toBeNull();
    expect(loc!.textContent!.trim()).toBe('');
  });

  it('keeps the location container but omits icon and text when locationLabel is empty', async () => {
    await setup({ locationLabel: '' });
    const loc = q('.location-display');
    expect(loc).not.toBeNull();
    expect(loc!.querySelector('mat-icon')).toBeNull();
    expect(loc!.textContent!.trim()).toBe('');
  });

  // ── Prompt set selector ─────────────────────────────────────────────────────

  it('hides the prompt set selector when promptSets is empty', async () => {
    await setup({ promptSets: [] });
    expect(q('.prompt-set-selector')).toBeNull();
    expect(fixture.debugElement.query(By.directive(MatSelect))).toBeNull();
  });

  it('shows the prompt set selector with the active set selected', async () => {
    await setup({ promptSets: PROMPT_SETS, activePromptSetName: 'Chill' });
    expect(q('.prompt-set-selector')).not.toBeNull();
    const select = fixture.debugElement.query(By.directive(MatSelect));
    expect(select).not.toBeNull();
    const instance = select.componentInstance as MatSelect;
    expect(instance.value).toBe('Chill');
    expect(select.nativeElement.getAttribute('aria-label')).toBe('Active prompt set');
  });

  it('renders one option per prompt set when the select is opened', async () => {
    await setup({ promptSets: PROMPT_SETS, activePromptSetName: 'Default' });
    const select = fixture.debugElement.query(By.directive(MatSelect)).componentInstance as MatSelect;
    select.open();
    fixture.detectChanges();
    await fixture.whenStable();
    const options = Array.from(document.querySelectorAll('mat-option')).map(o => o.textContent!.trim());
    expect(options).toEqual(['Default', 'Chill']);
    select.close();
    fixture.detectChanges();
    await fixture.whenStable();
  });

  it('emits promptSetChanged with the selected name on selectionChange', async () => {
    await setup({ promptSets: PROMPT_SETS, activePromptSetName: 'Default' });
    const emitted: string[] = [];
    fixture.componentInstance.promptSetChanged.subscribe(v => emitted.push(v));

    const select = fixture.debugElement.query(By.directive(MatSelect)).componentInstance as MatSelect;
    select.selectionChange.emit(new MatSelectChange(select, 'Chill'));

    expect(emitted).toEqual(['Chill']);
  });

  // ── Memory widget ───────────────────────────────────────────────────────────

  it('renders used/total label, fill, aria values and progressbar role', async () => {
    await setup({ memoryUsed: 5, memoryTotal: 25 });
    expect(q('.memory-widget')!.getAttribute('aria-label')).toBe('Session memory usage');
    expect(q('.memory-label')!.textContent!.trim()).toBe('5/25');
    const bar = memoryBar();
    expect(bar.getAttribute('role')).toBe('progressbar');
    expect(bar.style.getPropertyValue('--fill')).toBe('0.2');
    expect(bar.getAttribute('aria-valuenow')).toBe('5');
    expect(bar.getAttribute('aria-valuemax')).toBe('25');
    expect(bar.classList).not.toContain('memory-bar--high');
    expect(q('.memory-widget')!.classList).not.toContain('memory-widget--disabled');
    expect(cmp().memoryFill()).toBe(0.2);
    expect(cmp().memoryHigh()).toBe(false);
  });

  it('computes fill 0 (not NaN) when memoryTotal is 0', async () => {
    await setup({ memoryUsed: 0, memoryTotal: 0 });
    expect(cmp().memoryFill()).toBe(0);
    expect(cmp().memoryHigh()).toBe(false);
    expect(memoryBar().style.getPropertyValue('--fill')).toBe('0');
    expect(q('.memory-label')!.textContent!.trim()).toBe('0/0');
  });

  it('does not flag high when fill is exactly 0.8', async () => {
    await setup({ memoryUsed: 20, memoryTotal: 25 });
    expect(cmp().memoryFill()).toBe(0.8);
    expect(cmp().memoryHigh()).toBe(false);
    expect(memoryBar().classList).not.toContain('memory-bar--high');
  });

  it('flags .memory-bar--high when fill exceeds 0.8', async () => {
    await setup({ memoryUsed: 21, memoryTotal: 25 });
    expect(cmp().memoryHigh()).toBe(true);
    expect(memoryBar().classList).toContain('memory-bar--high');
  });

  it('recomputes fill when inputs change', async () => {
    await setup({ memoryUsed: 5, memoryTotal: 25 });
    expect(memoryBar().classList).not.toContain('memory-bar--high');
    await update({ memoryUsed: 24 });
    expect(memoryBar().classList).toContain('memory-bar--high');
    expect(q('.memory-label')!.textContent!.trim()).toBe('24/25');
  });

  it('renders a zeroed, disabled widget when sessionDisabled is true', async () => {
    await setup({ memoryUsed: 21, memoryTotal: 25, sessionDisabled: true });
    expect(q('.memory-widget')!.classList).toContain('memory-widget--disabled');
    expect(q('.memory-label')!.textContent!.trim()).toBe('0/0');
    const bar = memoryBar();
    expect(bar.style.getPropertyValue('--fill')).toBe('0');
    expect(bar.getAttribute('aria-valuenow')).toBe('0');
    expect(bar.getAttribute('aria-valuemax')).toBe('0');
    expect(bar.classList).not.toContain('memory-bar--high');
    expect(bustBtn().disabled).toBe(true);
  });

  // ── Buttons ─────────────────────────────────────────────────────────────────

  it('emits bustMemoryClicked when the bust button is clicked', async () => {
    await setup();
    let count = 0;
    fixture.componentInstance.bustMemoryClicked.subscribe(() => count++);
    const btn = bustBtn();
    expect(btn.disabled).toBe(false);
    expect(btn.getAttribute('aria-label')).toBe('Clear session memory');
    btn.click();
    expect(count).toBe(1);
  });

  it('does not emit bustMemoryClicked when session is disabled', async () => {
    await setup({ sessionDisabled: true });
    let count = 0;
    fixture.componentInstance.bustMemoryClicked.subscribe(() => count++);
    bustBtn().click();
    expect(count).toBe(0);
  });

  it('emits openDiaryClicked when the diary button is clicked', async () => {
    await setup();
    let count = 0;
    fixture.componentInstance.openDiaryClicked.subscribe(() => count++);
    const btn = q<HTMLButtonElement>('button.diary-btn')!;
    expect(btn.getAttribute('aria-label')).toBe('Open musical diary');
    btn.click();
    expect(count).toBe(1);
  });

  it('emits openSettingsClicked when the settings button is clicked', async () => {
    await setup();
    let count = 0;
    fixture.componentInstance.openSettingsClicked.subscribe(() => count++);
    const btn = q<HTMLButtonElement>('button.settings-btn')!;
    expect(btn.getAttribute('aria-label')).toBe('Open settings');
    btn.click();
    expect(count).toBe(1);
  });
});
