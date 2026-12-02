import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MatDialogRef } from '@angular/material/dialog';
import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting, HttpTestingController } from '@angular/common/http/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { provideAnimationsAsync } from '@angular/platform-browser/animations/async';
import { FormGroup } from '@angular/forms';
import { vi } from 'vitest';
import { SettingsModalComponent, SETTINGS_GROUPS } from './settings-modal.component';
import { SettingsService } from '../../core/services/settings.service';
import { PromptSet } from '../../core/models/prompt-set.model';

const AUTO_SWITCH = 'AUTO_SWITCH_TO_DISCUSS_AFTER_RECOMMENDATIONS';
const AUTO_SWITCH_LABEL = 'Auto-switch to Discuss mode after recommendations load';

/** Typed view of the component's protected members, for test access only. */
interface SettingsModalInternals {
  form: FormGroup;
  loading(): boolean;
  psLoading(): boolean;
  psSaving(): boolean;
  psError(): string | null;
  saveError(): string | null;
  saving: { (): boolean; set(v: boolean): void };
  provider(): string;
  useLocation: { (): boolean; set(v: boolean): void };
  useWeather: { (): boolean; set(v: boolean): void };
  editingId(): number | null;
  addingNew(): boolean;
  editName: { (): string; set(v: string): void };
  editUseSession: { (): boolean; set(v: boolean): void };
  editPrompt: { (): string; set(v: string): void };
  selectProvider(p: string): void;
  modelLabel(key: string, fallback: string): string;
  isRevealed(key: string): boolean;
  toggleReveal(key: string): void;
  fieldType(field: { key: string; type: string }): string;
  placeholderFor(field: { key: string; type: string; placeholder?: string }): string;
  resetField(key: string): void;
  clearField(key: string): void;
  startEdit(ps: PromptSet): void;
  cancelEdit(): void;
  startAdd(): void;
  saveEdit(id: number): void;
  saveNew(): void;
  deletePromptSet(ps: PromptSet): void;
  save(): void;
  cancel(): void;
}

const DEFAULT_SET: PromptSet = { id: 1, name: 'Default', useSession: true, recommendationPrompt: 'Recommend music.' };
const NO_SESSION_SET: PromptSet = { id: 2, name: 'Fresh', useSession: false, recommendationPrompt: 'Fresh.' };

describe('SettingsModalComponent', () => {
  let fixture: ComponentFixture<SettingsModalComponent>;
  let component: SettingsModalComponent;
  let c: SettingsModalInternals;
  let http: HttpTestingController;
  let closeSpy: ReturnType<typeof vi.fn>;

  beforeEach(async () => {
    closeSpy = vi.fn();
    localStorage.removeItem('reco-provider');

    await TestBed.configureTestingModule({
      imports: [SettingsModalComponent],
      providers: [
        provideZonelessChangeDetection(),
        provideHttpClient(),
        provideHttpClientTesting(),
        provideAnimationsAsync(),
        SettingsService,
        { provide: MatDialogRef, useValue: { close: closeSpy } },
      ],
    }).compileComponents();

    fixture   = TestBed.createComponent(SettingsModalComponent);
    component = fixture.componentInstance;
    c         = component as unknown as SettingsModalInternals;
    http      = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    vi.unstubAllGlobals();
    localStorage.removeItem('reco-provider');
    http.verify();
  });

  function flushInit(
    settingsOverride?: object,
    defaults: Record<string, string> = {},
    promptSets: PromptSet[] = [DEFAULT_SET],
  ): void {
    http.expectOne(r => r.method === 'GET' && r.url === '/api/prompt-sets').flush(promptSets);
    http.expectOne('/api/settings').flush(settingsOverride ?? { settings: [] });
    http.expectOne('/api/settings/defaults').flush(defaults);
  }

  async function init(
    settingsOverride?: object,
    defaults: Record<string, string> = {},
    promptSets: PromptSet[] = [DEFAULT_SET],
  ): Promise<void> {
    fixture.detectChanges();
    flushInit(settingsOverride, defaults, promptSets);
    await fixture.whenStable();
    fixture.detectChanges();
  }

  async function render(): Promise<void> {
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
  }

  function host(): HTMLElement {
    return fixture.nativeElement as HTMLElement;
  }

  function savePut() {
    return http.expectOne(r => r.method === 'PUT' && r.url === '/api/settings');
  }

  it('shows spinner while loading', () => {
    fixture.detectChanges();
    const spinner = host().querySelector('mat-spinner');
    expect(spinner).toBeTruthy();
    flushInit();
  });

  it('pre-populates form fields from API response', async () => {
    await init({ settings: [{ key: 'GEMINI_API_KEY', value: 'abc123' }] });
    expect(c.form.get('GEMINI_API_KEY')?.value).toBe('abc123');
  });

  it('hides spinner after load', async () => {
    await init();
    expect(host().querySelector('mat-spinner')).toBeFalsy();
  });

  it('cancel() closes dialog with false', async () => {
    await init();
    c.cancel();
    expect(closeSpy).toHaveBeenCalledWith(false);
  });

  it('save() sends PUT with form values and closes with true', async () => {
    await init();

    c.form.get('GEMINI_API_KEY')?.setValue('newkey');
    c.save();

    const req = savePut();
    expect(req.request.method).toBe('PUT');
    expect(req.request.body.settings['GEMINI_API_KEY']).toBe('newkey');
    req.flush(null, { status: 204, statusText: 'No Content' });

    await fixture.whenStable();
    expect(closeSpy).toHaveBeenCalledWith(true);
  });

  it('save() sends null for blank fields', async () => {
    await init({ settings: [{ key: 'GEMINI_API_KEY', value: 'oldkey' }] });

    c.form.get('GEMINI_API_KEY')?.setValue('');
    c.save();

    const req = savePut();
    expect(req.request.body.settings['GEMINI_API_KEY']).toBeNull();
    req.flush(null, { status: 204, statusText: 'No Content' });
  });

  it('shows error message when save fails', async () => {
    await init();

    c.save();
    savePut().flush(null, { status: 500, statusText: 'Error' });
    await render();

    expect(c.saveError()).not.toBeNull();
    expect(host().querySelector('.settings-error')?.textContent).toContain('Could not save settings');
    expect(c.saving()).toBe(false);
  });

  it('renders the 3 Active Voice provider toggle buttons (Inner Whisper, Inner Shout, Gemini)', async () => {
    await init();

    const toggles = host().querySelectorAll('.provider-toggle mat-button-toggle');
    expect(toggles.length).toBe(3);

    const labels = Array.from(host().querySelectorAll('.provider-toggle mat-button-toggle button'))
      .map(b => b.getAttribute('aria-label'));
    expect(labels).toEqual(['Inner Whisper', 'Inner Shout', 'Cosmic Voice']);

    const text = Array.from(toggles).map(t => t.textContent?.trim());
    expect(text).toEqual(['llama3.1:8b', 'gemma4:e4b', 'gemini-2.5-pro']);
  });

  // ── AUTO_SWITCH_TO_DISCUSS_AFTER_RECOMMENDATIONS checkbox (Epic #66 FR-5.1 / AC-6) ──

  describe('auto-switch to Discuss checkbox', () => {
    it('is defined in the Recommendations group right after RECOMMENDATION_HISTORY_MAX_ROWS', () => {
      const rec = SETTINGS_GROUPS.find(g => g.title === 'Recommendations');
      const keys = rec?.fields.map(f => f.key) ?? [];
      const idx = keys.indexOf('RECOMMENDATION_HISTORY_MAX_ROWS');
      expect(keys[idx + 1]).toBe(AUTO_SWITCH);

      const field = rec?.fields.find(f => f.key === AUTO_SWITCH);
      expect(field).toEqual({ key: AUTO_SWITCH, label: AUTO_SWITCH_LABEL, type: 'checkbox' });
    });

    it('renders as a mat-checkbox under Recommendations with a reset button and no "Leave blank" hint', async () => {
      await init();

      const section = Array.from(host().querySelectorAll('section.settings-group'))
        .find(s => s.querySelector('.settings-group-title')?.textContent?.trim() === 'Recommendations');
      expect(section).toBeTruthy();

      const checkbox = section!.querySelector('mat-checkbox.settings-checkbox');
      expect(checkbox).toBeTruthy();
      expect(checkbox!.textContent).toContain(AUTO_SWITCH_LABEL);
      expect(checkbox!.closest('mat-form-field')).toBeNull();

      const row = checkbox!.closest('.field-row');
      expect(row).toBeTruthy();
      const reset = row!.querySelector('button.reset-field-btn');
      expect(reset?.getAttribute('aria-label')).toBe(`Reset ${AUTO_SWITCH_LABEL} to default`);
      expect(reset?.textContent).toContain('restart_alt');
      expect(row!.querySelector('mat-hint')).toBeNull();
      expect(row!.textContent).not.toContain('Leave blank');
    });

    it('is checked when the stored value is "true"', async () => {
      await init({ settings: [{ key: AUTO_SWITCH, value: 'true' }] }, { [AUTO_SWITCH]: 'false' });
      expect(c.form.get(AUTO_SWITCH)?.value).toBe(true);
      const input = host().querySelector('mat-checkbox.settings-checkbox input') as HTMLInputElement;
      expect(input.checked).toBe(true);
    });

    it('is unchecked when the stored value is "false" even if the default is "true"', async () => {
      await init({ settings: [{ key: AUTO_SWITCH, value: 'false' }] }, { [AUTO_SWITCH]: 'true' });
      expect(c.form.get(AUTO_SWITCH)?.value).toBe(false);
    });

    it('falls back to the API default "false" when the key is absent', async () => {
      await init({ settings: [] }, { [AUTO_SWITCH]: 'false' });
      expect(c.form.get(AUTO_SWITCH)?.value).toBe(false);
    });

    it('falls back to the API default when the stored value is null', async () => {
      await init({ settings: [{ key: AUTO_SWITCH, value: null }] }, { [AUTO_SWITCH]: 'true' });
      expect(c.form.get(AUTO_SWITCH)?.value).toBe(true);
    });

    it('is checked when the key is absent and the API default is "true"', async () => {
      await init({ settings: [] }, { [AUTO_SWITCH]: 'true' });
      expect(c.form.get(AUTO_SWITCH)?.value).toBe(true);
    });

    it('is unchecked when neither a stored value nor a default exists', async () => {
      await init({ settings: [] }, {});
      expect(c.form.get(AUTO_SWITCH)?.value).toBe(false);
    });

    it('starts as a boolean false control before data loads', () => {
      fixture.detectChanges();
      const checkboxBefore = c.form.get(AUTO_SWITCH)?.value;
      const textBefore = c.form.get('GEMINI_MODEL')?.value;
      flushInit();
      expect(checkboxBefore).toBe(false);
      expect(textBefore).toBe('');
    });

    it('resetField sets the control to true when the API default is "true"', async () => {
      await init({ settings: [{ key: AUTO_SWITCH, value: 'false' }] }, { [AUTO_SWITCH]: 'true' });
      c.resetField(AUTO_SWITCH);
      expect(c.form.get(AUTO_SWITCH)?.value).toBe(true);
    });

    it('resetField sets the control to false when the API default is "false"', async () => {
      await init({ settings: [{ key: AUTO_SWITCH, value: 'true' }] }, { [AUTO_SWITCH]: 'false' });
      c.resetField(AUTO_SWITCH);
      expect(c.form.get(AUTO_SWITCH)?.value).toBe(false);
    });

    it('clicking the reset button restores the default', async () => {
      await init({ settings: [{ key: AUTO_SWITCH, value: 'true' }] }, { [AUTO_SWITCH]: 'false' });
      const row = host().querySelector('mat-checkbox.settings-checkbox')!.closest('.field-row')!;
      (row.querySelector('button.reset-field-btn') as HTMLButtonElement).click();
      expect(c.form.get(AUTO_SWITCH)?.value).toBe(false);
    });

    it('resetField leaves the control unchanged when no default exists', async () => {
      await init({ settings: [{ key: AUTO_SWITCH, value: 'true' }] }, {});
      c.resetField(AUTO_SWITCH);
      expect(c.form.get(AUTO_SWITCH)?.value).toBe(true);
    });

    it('save() serializes the checkbox as "true"', async () => {
      await init({ settings: [] }, { [AUTO_SWITCH]: 'false' });
      c.form.get(AUTO_SWITCH)?.setValue(true);
      c.save();
      const req = savePut();
      expect(req.request.body.settings[AUTO_SWITCH]).toBe('true');
      req.flush(null, { status: 204, statusText: 'No Content' });
    });

    it('save() serializes the checkbox as "false" and leaves other fields unchanged', async () => {
      await init(
        { settings: [{ key: AUTO_SWITCH, value: 'true' }, { key: 'GEMINI_MODEL', value: '  gemini-x  ' }] },
        { [AUTO_SWITCH]: 'false' },
      );
      c.form.get(AUTO_SWITCH)?.setValue(false);
      c.useLocation.set(true);
      c.save();
      const req = savePut();
      const body = req.request.body.settings as Record<string, string | null>;
      expect(body[AUTO_SWITCH]).toBe('false');
      expect(body['GEMINI_MODEL']).toBe('gemini-x');
      expect(body['GEMINI_API_KEY']).toBeNull();
      expect(body['RECOMMENDATION_MIN_TRACKS']).toBeNull();
      expect(body['USE_USER_LOCATION']).toBe('true');
      expect(body['USE_CURRENT_WEATHER']).toBe('false');
      req.flush(null, { status: 204, statusText: 'No Content' });
    });
  });

  // ── Init ─────────────────────────────────────────────────────────────────────

  describe('init', () => {
    it('ignores unknown keys and maps null values of text fields to empty string', async () => {
      await init({ settings: [
        { key: 'UNKNOWN_KEY', value: 'x' },
        { key: 'GEMINI_MODEL', value: null },
      ] });
      expect(c.form.contains('UNKNOWN_KEY')).toBe(false);
      expect(c.form.get('GEMINI_MODEL')?.value).toBe('');
    });

    it('sets environmental context toggles from stored values', async () => {
      await init({ settings: [
        { key: 'USE_USER_LOCATION', value: 'true' },
        { key: 'USE_CURRENT_WEATHER', value: 'true' },
      ] });
      expect(c.useLocation()).toBe(true);
      expect(c.useWeather()).toBe(true);
    });

    it('keeps environmental context toggles off for non-"true" values', async () => {
      await init({ settings: [
        { key: 'USE_USER_LOCATION', value: 'false' },
        { key: 'USE_CURRENT_WEATHER', value: null },
      ] });
      expect(c.useLocation()).toBe(false);
      expect(c.useWeather()).toBe(false);
    });

    it('stops loading when the settings request fails', async () => {
      fixture.detectChanges();
      http.expectOne('/api/prompt-sets').flush([]);
      http.expectOne('/api/settings/defaults').flush({});
      http.expectOne('/api/settings').flush(null, { status: 500, statusText: 'Error' });
      await render();
      expect(c.loading()).toBe(false);
      expect(c.psLoading()).toBe(false);
    });

    it('swallows prompt-set load errors', async () => {
      fixture.detectChanges();
      http.expectOne('/api/prompt-sets').flush(null, { status: 500, statusText: 'Error' });
      http.expectOne('/api/settings').flush({ settings: [] });
      http.expectOne('/api/settings/defaults').flush({});
      await render();
      expect(c.loading()).toBe(false);
      expect(host().querySelectorAll('.ps-row').length).toBe(0);
    });

    it('shows "Loading…" for prompt sets while they are loading', async () => {
      fixture.detectChanges();
      http.expectOne('/api/prompt-sets').flush([]);
      // settings still pending -> loading() true; force main content to render
      (c as unknown as { loading: { set(v: boolean): void } }).loading.set(false);
      await render();
      expect(host().querySelector('.ps-hint')?.textContent).toContain('Loading');
      http.expectOne('/api/settings').flush({ settings: [] });
      http.expectOne('/api/settings/defaults').flush({});
    });
  });

  // ── Provider selection ──────────────────────────────────────────────────────

  describe('provider', () => {
    it('defaults to gemini when nothing is stored', () => {
      expect(c.provider()).toBe('gemini');
    });

    it('reads the stored provider from localStorage', () => {
      localStorage.setItem('reco-provider', 'inner-shout');
      const other = TestBed.createComponent(SettingsModalComponent);
      expect((other.componentInstance as unknown as SettingsModalInternals).provider()).toBe('inner-shout');
    });

    it('selectProvider updates the signal and persists to localStorage', async () => {
      await init();
      c.selectProvider('inner-whisper');
      expect(c.provider()).toBe('inner-whisper');
      expect(localStorage.getItem('reco-provider')).toBe('inner-whisper');
    });

    it('selecting a toggle in the template calls selectProvider', async () => {
      await init();
      const btn = host().querySelector('mat-button-toggle[value="inner-shout"] button') as HTMLButtonElement;
      btn.click();
      expect(c.provider()).toBe('inner-shout');
    });

    it('modelLabel uses the configured value when set, fallback otherwise', async () => {
      await init({ settings: [{ key: 'OLLAMA_SHOUT_MODEL', value: ' custom:1b ' }] });
      expect(c.modelLabel('OLLAMA_SHOUT_MODEL', 'gemma4:e4b')).toBe('custom:1b');
      expect(c.modelLabel('OLLAMA_WHISPER_MODEL', 'llama3.1:8b')).toBe('llama3.1:8b');
      expect(c.modelLabel('NOT_A_FIELD', 'fb')).toBe('fb');
    });
  });

  // ── Environmental context checkboxes ────────────────────────────────────────

  describe('environmental context checkboxes', () => {
    it('toggle the signals via the template', async () => {
      await init();
      const inputs = Array.from(host().querySelectorAll('.checkbox-row input[type="checkbox"]')) as HTMLInputElement[];
      expect(inputs.length).toBe(2);
      inputs[0].click();
      inputs[1].click();
      expect(c.useLocation()).toBe(true);
      expect(c.useWeather()).toBe(true);
    });
  });

  // ── Field helpers ───────────────────────────────────────────────────────────

  describe('field helpers', () => {
    it('toggleReveal flips password visibility and fieldType follows', async () => {
      await init();
      const pw = { key: 'GEMINI_API_KEY', type: 'password' };
      expect(c.isRevealed('GEMINI_API_KEY')).toBe(false);
      expect(c.fieldType(pw)).toBe('password');
      c.toggleReveal('GEMINI_API_KEY');
      expect(c.isRevealed('GEMINI_API_KEY')).toBe(true);
      expect(c.fieldType(pw)).toBe('text');
      expect(c.fieldType({ key: 'GEMINI_MODEL', type: 'text' })).toBe('text');
    });

    it('the reveal button in the template toggles input type and label', async () => {
      await init();
      const btn = host().querySelector('button[aria-label="Show value"]') as HTMLButtonElement;
      expect(btn).toBeTruthy();
      const input = btn.closest('mat-form-field')!.querySelector('input') as HTMLInputElement;
      expect(input.type).toBe('password');
      btn.click();
      await render();
      expect(btn.getAttribute('aria-label')).toBe('Hide value');
      expect(btn.textContent).toContain('visibility_off');
      expect(input.type).toBe('text');
    });

    it('placeholderFor prefers API default, then static placeholder, then empty', async () => {
      await init(undefined, { GEMINI_MODEL: 'gemini-2.5-pro' });
      expect(c.placeholderFor({ key: 'GEMINI_MODEL', type: 'text', placeholder: 'static' })).toBe('gemini-2.5-pro');
      expect(c.placeholderFor({ key: 'CLEMENTINE_DB_PATH', type: 'text', placeholder: 'Path' })).toBe('Path');
      expect(c.placeholderFor({ key: 'X', type: 'text' })).toBe('');
    });

    it('resetField of a text field restores the API default string', async () => {
      await init({ settings: [{ key: 'GEMINI_MODEL', value: 'other' }] }, { GEMINI_MODEL: 'gemini-2.5-pro' });
      c.resetField('GEMINI_MODEL');
      expect(c.form.get('GEMINI_MODEL')?.value).toBe('gemini-2.5-pro');
    });

    it('resetField of a text field without default leaves it unchanged', async () => {
      await init({ settings: [{ key: 'GEMINI_MODEL', value: 'other' }] }, {});
      c.resetField('GEMINI_MODEL');
      expect(c.form.get('GEMINI_MODEL')?.value).toBe('other');
    });

    it('the clear-all button empties the avoided-artists textarea', async () => {
      await init({ settings: [{ key: 'AVOIDED_ARTISTS', value: 'A\nB' }] });
      const btn = host().querySelector('button[aria-label="Clear Avoid these artists (one per line)"]') as HTMLButtonElement;
      expect(btn).toBeTruthy();
      btn.click();
      expect(c.form.get('AVOIDED_ARTISTS')?.value).toBe('');
    });

    it('secret fields have no reset button; clearable fields have no hint', async () => {
      await init();
      expect(host().querySelector('button[aria-label="Reset API Key to default"]')).toBeNull();
      const clearRow = host().querySelector('button[aria-label^="Clear "]')!.closest('.field-row')!;
      expect(clearRow.querySelector('mat-hint')).toBeNull();
      expect(clearRow.querySelector('textarea')).toBeTruthy();
    });
  });

  // ── Save ────────────────────────────────────────────────────────────────────

  describe('save', () => {
    it('ignores a second save while one is in flight', async () => {
      await init();
      c.save();
      c.save();
      const reqs = http.match(r => r.method === 'PUT' && r.url === '/api/settings');
      expect(reqs.length).toBe(1);
      await render();
      expect(host().querySelector('.settings-actions mat-spinner')).toBeTruthy();
      reqs[0].flush(null, { status: 204, statusText: 'No Content' });
    });

    it('submitting the settings form is prevented', async () => {
      await init();
      const form = host().querySelector('form.settings-form') as HTMLFormElement;
      const evt = new Event('submit', { cancelable: true });
      form.dispatchEvent(evt);
      expect(evt.defaultPrevented).toBe(true);
    });

    it('clicking the dialog Cancel button closes with false', async () => {
      await init();
      const buttons = Array.from(host().querySelectorAll('.settings-actions button')) as HTMLButtonElement[];
      buttons[0].click();
      expect(closeSpy).toHaveBeenCalledWith(false);
    });

    it('clicking the dialog Save button sends the PUT and closes with true', async () => {
      await init();
      const buttons = Array.from(host().querySelectorAll('.settings-actions button')) as HTMLButtonElement[];
      buttons[1].click();
      savePut().flush(null, { status: 204, statusText: 'No Content' });
      await fixture.whenStable();
      expect(closeSpy).toHaveBeenCalledWith(true);
    });

    it('serializes environmental context toggles', async () => {
      await init();
      c.useWeather.set(true);
      c.save();
      const req = savePut();
      expect(req.request.body.settings['USE_USER_LOCATION']).toBe('false');
      expect(req.request.body.settings['USE_CURRENT_WEATHER']).toBe('true');
      req.flush(null, { status: 204, statusText: 'No Content' });
    });
  });

  // ── Deezer (Album art) rubric (Epic #84 / Sub-Issue #91: FR-1, FR-2, AC-1..AC-3) ──

  describe('Deezer (Album art) settings group', () => {
    const DEEZER_KEY = 'DEEZER_BASE_URL';
    const DEEZER_TITLE = 'Deezer (Album art)';
    const DEEZER_DEFAULT = 'https://api.deezer.com/search/album';
    const LEGACY_KEYS = ['LASTFM_API_KEY', 'LASTFM_BASE_URL'];

    function deezerSection(): Element | undefined {
      return Array.from(host().querySelectorAll('section.settings-group'))
        .find(s => s.querySelector('h3.settings-group-title')?.textContent?.trim() === DEEZER_TITLE);
    }

    // ── SETTINGS_GROUPS definition (AC-1) ──

    describe('SETTINGS_GROUPS definition', () => {
      it('has no Last.fm group and no LASTFM_* field', () => {
        expect(SETTINGS_GROUPS.map(g => g.title)).not.toContain('Last.fm (Album art)');
        const keys = SETTINGS_GROUPS.flatMap(g => g.fields).map(f => f.key);
        for (const legacy of LEGACY_KEYS) expect(keys).not.toContain(legacy);
      });

      it('places the Deezer group between "Ollama (Inner Voices)" and "Clementine"', () => {
        const titles = SETTINGS_GROUPS.map(g => g.title);
        const ollama = titles.indexOf('Ollama (Inner Voices)');
        expect(ollama).toBeGreaterThanOrEqual(0);
        expect(titles[ollama + 1]).toBe(DEEZER_TITLE);
        expect(titles[ollama + 2]).toBe('Clementine');
        expect(titles.indexOf(DEEZER_TITLE)).toBe(2);
      });

      it('defines exactly one non-secret DEEZER_BASE_URL text field with no placeholder', () => {
        const group = SETTINGS_GROUPS.find(g => g.title === DEEZER_TITLE);
        expect(group).toEqual({
          title: DEEZER_TITLE,
          fields: [{ key: DEEZER_KEY, label: 'Base URL', type: 'text' }],
        });
        const field = group!.fields[0];
        expect(field.isSecret).toBeUndefined();
        expect(field.clearable).toBeUndefined();
        expect(field.placeholder).toBeUndefined();
      });

      it('GEMINI_API_KEY is the only secret / password field', () => {
        const fields = SETTINGS_GROUPS.flatMap(g => g.fields);
        expect(fields.filter(f => f.isSecret).map(f => f.key)).toEqual(['GEMINI_API_KEY']);
        expect(fields.filter(f => f.type === 'password').map(f => f.key)).toEqual(['GEMINI_API_KEY']);
      });
    });

    // ── DOM rendering (AC-2) ──

    describe('rendering', () => {
      it('renders the Deezer heading with exactly one resettable field row', async () => {
        await init(undefined, { [DEEZER_KEY]: DEEZER_DEFAULT });
        const section = deezerSection();
        expect(section).toBeTruthy();
        expect(section!.querySelectorAll('.field-row').length).toBe(1);
        expect(section!.querySelectorAll('.field-row.field-row--resettable').length).toBe(1);
      });

      it('renders a "Base URL" text input with the API default as placeholder and the hint', async () => {
        await init(undefined, { [DEEZER_KEY]: DEEZER_DEFAULT });
        const section = deezerSection()!;
        expect(section.querySelector('mat-label')?.textContent?.trim()).toBe('Base URL');
        const input = section.querySelector('input') as HTMLInputElement;
        expect(input).toBeTruthy();
        expect(input.type).toBe('text');
        expect(input.getAttribute('placeholder')).toBe(DEEZER_DEFAULT);
        expect(section.querySelector('mat-hint')?.textContent)
          .toContain('Leave blank to use environment variable or default');
      });

      it('uses an empty placeholder when no default is returned', async () => {
        await init(undefined, {});
        const input = deezerSection()!.querySelector('input') as HTMLInputElement;
        expect(input.getAttribute('placeholder') ?? '').toBe('');
      });

      it('has no reveal button and a restart_alt reset button with the right aria-label', async () => {
        await init(undefined, { [DEEZER_KEY]: DEEZER_DEFAULT });
        const section = deezerSection()!;
        expect(section.querySelector('button[aria-label="Show value"]')).toBeNull();
        expect(section.querySelector('button[aria-label="Hide value"]')).toBeNull();
        const reset = section.querySelector('button.reset-field-btn');
        expect(reset).toBeTruthy();
        expect(reset!.textContent).toContain('restart_alt');
        expect(reset!.getAttribute('aria-label')).toBe('Reset Base URL to default');
      });

      it('renders no Last.fm section', async () => {
        await init();
        const titles = Array.from(host().querySelectorAll('h3.settings-group-title'))
          .map(h => h.textContent?.trim());
        expect(titles).not.toContain('Last.fm (Album art)');
        expect(host().textContent).not.toMatch(/last\.?fm/i);
      });
    });

    // ── Init / legacy resilience / reset / save (AC-3) ──

    describe('form behaviour', () => {
      it('starts with an empty DEEZER_BASE_URL control and no LASTFM_* controls', () => {
        fixture.detectChanges();
        const before = c.form.get(DEEZER_KEY)?.value;
        const hasLegacy = LEGACY_KEYS.map(k => c.form.contains(k));
        flushInit();
        expect(before).toBe('');
        expect(hasLegacy).toEqual([false, false]);
      });

      it('pre-populates DEEZER_BASE_URL from GET /api/settings', async () => {
        await init({ settings: [{ key: DEEZER_KEY, value: 'https://mirror.example/search/album' }] });
        expect(c.form.get(DEEZER_KEY)?.value).toBe('https://mirror.example/search/album');
      });

      it('maps a null DEEZER_BASE_URL value to an empty string', async () => {
        await init({ settings: [{ key: DEEZER_KEY, value: null }] });
        expect(c.form.get(DEEZER_KEY)?.value).toBe('');
      });

      it('keeps DEEZER_BASE_URL empty when the key is absent', async () => {
        await init({ settings: [] });
        expect(c.form.get(DEEZER_KEY)?.value).toBe('');
      });

      it('ignores stale LASTFM_* entries in the GET response and never saves them', async () => {
        await init({ settings: [
          { key: 'LASTFM_API_KEY', value: 'stale-key' },
          { key: 'LASTFM_BASE_URL', value: 'https://ws.example/2.0/' },
          { key: DEEZER_KEY, value: 'https://mirror.example/search/album' },
        ] });
        for (const legacy of LEGACY_KEYS) expect(c.form.contains(legacy)).toBe(false);

        c.save();
        const req = savePut();
        const body = req.request.body.settings as Record<string, string | null>;
        for (const legacy of LEGACY_KEYS) expect(Object.keys(body)).not.toContain(legacy);
        expect(body[DEEZER_KEY]).toBe('https://mirror.example/search/album');
        req.flush(null, { status: 204, statusText: 'No Content' });
      });

      it('clicking the Deezer reset button restores the API default', async () => {
        await init(
          { settings: [{ key: DEEZER_KEY, value: 'https://mirror.example/search/album' }] },
          { [DEEZER_KEY]: DEEZER_DEFAULT },
        );
        (deezerSection()!.querySelector('button.reset-field-btn') as HTMLButtonElement).click();
        expect(c.form.get(DEEZER_KEY)?.value).toBe(DEEZER_DEFAULT);
      });

      it('resetField("DEEZER_BASE_URL") restores the API default', async () => {
        await init(
          { settings: [{ key: DEEZER_KEY, value: 'https://mirror.example/search/album' }] },
          { [DEEZER_KEY]: DEEZER_DEFAULT },
        );
        c.resetField(DEEZER_KEY);
        expect(c.form.get(DEEZER_KEY)?.value).toBe(DEEZER_DEFAULT);
      });

      it('resetField("DEEZER_BASE_URL") leaves the value unchanged when no default exists', async () => {
        await init({ settings: [{ key: DEEZER_KEY, value: 'https://mirror.example/search/album' }] }, {});
        c.resetField(DEEZER_KEY);
        expect(c.form.get(DEEZER_KEY)?.value).toBe('https://mirror.example/search/album');
      });

      it('save() trims DEEZER_BASE_URL and sends no LASTFM_* keys', async () => {
        await init();
        c.form.get(DEEZER_KEY)?.setValue('  https://custom.deezer.local/search/album  ');
        c.save();
        const req = savePut();
        const body = req.request.body.settings as Record<string, string | null>;
        expect(Object.keys(body)).toContain(DEEZER_KEY);
        expect(body[DEEZER_KEY]).toBe('https://custom.deezer.local/search/album');
        expect(Object.keys(body).filter(k => k.startsWith('LASTFM_'))).toEqual([]);
        req.flush(null, { status: 204, statusText: 'No Content' });
      });

      it('save() sends null for a blank DEEZER_BASE_URL', async () => {
        await init({ settings: [{ key: DEEZER_KEY, value: 'https://mirror.example/search/album' }] });
        c.form.get(DEEZER_KEY)?.setValue('');
        c.save();
        const req = savePut();
        const body = req.request.body.settings as Record<string, string | null>;
        expect(Object.keys(body)).toContain(DEEZER_KEY);
        expect(body[DEEZER_KEY]).toBeNull();
        req.flush(null, { status: 204, statusText: 'No Content' });
      });

      it('save() sends null for a whitespace-only DEEZER_BASE_URL', async () => {
        await init();
        c.form.get(DEEZER_KEY)?.setValue('   ');
        c.save();
        const req = savePut();
        const body = req.request.body.settings as Record<string, string | null>;
        expect(Object.keys(body)).toContain(DEEZER_KEY);
        expect(body[DEEZER_KEY]).toBeNull();
        req.flush(null, { status: 204, statusText: 'No Content' });
      });
    });
  });

  // ── Prompt set CRUD ─────────────────────────────────────────────────────────

  describe('prompt sets', () => {
    it('renders prompt set rows with session icons', async () => {
      await init(undefined, {}, [DEFAULT_SET, NO_SESSION_SET]);
      const rows = Array.from(host().querySelectorAll('.ps-row'));
      expect(rows.length).toBe(2);
      expect(rows[0].querySelector('.ps-session-icon')?.textContent?.trim()).toBe('memory');
      expect(rows[1].querySelector('.ps-session-icon')?.textContent?.trim()).toBe('memory_off');
      expect(host().querySelector('.ps-add-btn')).toBeTruthy();
    });

    it('edit flow: start, render form, save success', async () => {
      await init();
      (host().querySelector('button[aria-label="Edit prompt set"]') as HTMLButtonElement).click();
      await render();
      expect(c.editingId()).toBe(1);
      expect(c.editName()).toBe('Default');
      expect(host().querySelector('.ps-row .ps-form')).toBeTruthy();
      expect(host().querySelector('.ps-add-btn')).toBeNull();

      c.editName.set(' Renamed ');
      c.saveEdit(1);
      const req = http.expectOne(r => r.method === 'PUT' && r.url === '/api/prompt-sets/1');
      expect(req.request.body).toEqual({ name: 'Renamed', useSession: true, recommendationPrompt: 'Recommend music.' });
      req.flush({ ...DEFAULT_SET, name: 'Renamed' });
      expect(c.psSaving()).toBe(false);
      expect(c.editingId()).toBeNull();
    });

    function typeInto(el: HTMLInputElement | HTMLTextAreaElement, value: string): void {
      el.value = value;
      el.dispatchEvent(new Event('input'));
    }

    it('edit form: typing, toggling session and clicking Save sends the edited values', async () => {
      await init();
      (host().querySelector('button[aria-label="Edit prompt set"]') as HTMLButtonElement).click();
      await render();

      const form = host().querySelector('.ps-row .ps-form')!;
      typeInto(form.querySelector('input[name="psEditName"]') as HTMLInputElement, 'Edited');
      (form.querySelector('mat-checkbox input[type="checkbox"]') as HTMLInputElement).click();
      typeInto(form.querySelector('textarea[name="psEditPrompt"]') as HTMLTextAreaElement, 'New prompt');
      expect(c.editName()).toBe('Edited');
      expect(c.editUseSession()).toBe(false);
      expect(c.editPrompt()).toBe('New prompt');

      const [saveBtn] = Array.from(form.querySelectorAll('.ps-form-actions button')) as HTMLButtonElement[];
      saveBtn.click();
      const req = http.expectOne(r => r.method === 'PUT' && r.url === '/api/prompt-sets/1');
      expect(req.request.body).toEqual({ name: 'Edited', useSession: false, recommendationPrompt: 'New prompt' });
      req.flush({ ...DEFAULT_SET, name: 'Edited' });
      expect(c.editingId()).toBeNull();
    });

    it('edit form: clicking Cancel leaves edit mode without a request', async () => {
      await init();
      (host().querySelector('button[aria-label="Edit prompt set"]') as HTMLButtonElement).click();
      await render();
      const buttons = Array.from(host().querySelectorAll('.ps-row .ps-form-actions button')) as HTMLButtonElement[];
      buttons[1].click();
      expect(c.editingId()).toBeNull();
      http.expectNone(r => r.url.startsWith('/api/prompt-sets/'));
    });

    it('add form: typing, toggling session and clicking Create posts the new set', async () => {
      await init();
      (host().querySelector('.ps-add-btn') as HTMLButtonElement).click();
      await render();

      typeInto(host().querySelector('input[name="psNewName"]') as HTMLInputElement, 'Brand new');
      const addForm = host().querySelector('input[name="psNewName"]')!.closest('.ps-form')!;
      (addForm.querySelector('mat-checkbox input[type="checkbox"]') as HTMLInputElement).click();
      typeInto(host().querySelector('textarea[name="psNewPrompt"]') as HTMLTextAreaElement, 'Prompt X');
      expect(c.editName()).toBe('Brand new');
      expect(c.editUseSession()).toBe(false);
      expect(c.editPrompt()).toBe('Prompt X');

      const [createBtn] = Array.from(addForm.querySelectorAll('.ps-form-actions button')) as HTMLButtonElement[];
      createBtn.click();
      const req = http.expectOne(r => r.method === 'POST' && r.url === '/api/prompt-sets');
      expect(req.request.body).toEqual({ name: 'Brand new', useSession: false, recommendationPrompt: 'Prompt X' });
      req.flush({ id: 3, name: 'Brand new', useSession: false, recommendationPrompt: 'Prompt X' });
      expect(c.addingNew()).toBe(false);
    });

    it('add form: clicking Cancel leaves add mode without a request', async () => {
      await init();
      (host().querySelector('.ps-add-btn') as HTMLButtonElement).click();
      await render();
      const addForm = host().querySelector('input[name="psNewName"]')!.closest('.ps-form')!;
      (addForm.querySelectorAll('.ps-form-actions button')[1] as HTMLButtonElement).click();
      expect(c.addingNew()).toBe(false);
      http.expectNone(r => r.method === 'POST');
    });

    it('saveEdit requires a name', async () => {
      await init();
      c.startEdit(DEFAULT_SET);
      c.editName.set('   ');
      c.saveEdit(1);
      await render();
      expect(c.psError()).toBe('Name is required.');
      expect(host().querySelector('.ps-error')?.textContent).toContain('Name is required.');
    });

    it('saveEdit shows the server error message', async () => {
      await init();
      c.startEdit(DEFAULT_SET);
      c.saveEdit(1);
      http.expectOne('/api/prompt-sets/1').flush({ error: 'Duplicate name' }, { status: 409, statusText: 'Conflict' });
      expect(c.psError()).toBe('Duplicate name');
      expect(c.psSaving()).toBe(false);
    });

    it('saveEdit falls back to a generic error message', async () => {
      await init();
      c.startEdit(DEFAULT_SET);
      c.saveEdit(1);
      http.expectOne('/api/prompt-sets/1').flush(null, { status: 500, statusText: 'Error' });
      expect(c.psError()).toBe('Could not save.');
    });

    it('cancelEdit resets editing state', async () => {
      await init();
      c.startEdit(DEFAULT_SET);
      c.cancelEdit();
      expect(c.editingId()).toBeNull();
      expect(c.addingNew()).toBe(false);
      expect(c.psError()).toBeNull();
    });

    it('add flow: start via button, render form, create success', async () => {
      await init();
      (host().querySelector('.ps-add-btn') as HTMLButtonElement).click();
      await render();
      expect(c.addingNew()).toBe(true);
      expect(host().querySelector('.ps-add-btn')).toBeNull();
      expect(host().querySelector('input[name="psNewName"]')).toBeTruthy();

      c.editName.set('New');
      c.editUseSession.set(false);
      c.editPrompt.set('P');
      c.saveNew();
      const req = http.expectOne(r => r.method === 'POST' && r.url === '/api/prompt-sets');
      expect(req.request.body).toEqual({ name: 'New', useSession: false, recommendationPrompt: 'P' });
      req.flush({ id: 3, name: 'New', useSession: false, recommendationPrompt: 'P' });
      expect(c.addingNew()).toBe(false);
      expect(c.psSaving()).toBe(false);
    });

    it('saveNew requires a name', async () => {
      await init();
      c.startAdd();
      c.saveNew();
      expect(c.psError()).toBe('Name is required.');
    });

    it('saveNew shows the server error message', async () => {
      await init();
      c.startAdd();
      c.editName.set('X');
      c.saveNew();
      http.expectOne('/api/prompt-sets').flush({ error: 'Bad' }, { status: 400, statusText: 'Bad Request' });
      expect(c.psError()).toBe('Bad');
    });

    it('saveNew falls back to a generic error message', async () => {
      await init();
      c.startAdd();
      c.editName.set('X');
      c.saveNew();
      http.expectOne('/api/prompt-sets').flush(null, { status: 500, statusText: 'Error' });
      expect(c.psError()).toBe('Could not create.');
    });

    it('deletePromptSet does nothing when not confirmed', async () => {
      vi.stubGlobal('confirm', vi.fn(() => false));
      await init();
      (host().querySelector('button[aria-label="Delete prompt set"]') as HTMLButtonElement).click();
      http.expectNone(r => r.method === 'DELETE');
    });

    it('deletePromptSet deletes when confirmed and swallows errors', async () => {
      vi.stubGlobal('confirm', vi.fn(() => true));
      await init(undefined, {}, [DEFAULT_SET, NO_SESSION_SET]);
      c.deletePromptSet(NO_SESSION_SET);
      http.expectOne(r => r.method === 'DELETE' && r.url === '/api/prompt-sets/2').flush(null);
      c.deletePromptSet(DEFAULT_SET);
      http.expectOne(r => r.method === 'DELETE' && r.url === '/api/prompt-sets/1')
        .flush(null, { status: 500, statusText: 'Error' });
      expect(c.psError()).toBeNull();
    });
  });
});
