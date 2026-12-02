import { Component, OnInit, signal } from '@angular/core';
import { FormsModule, ReactiveFormsModule, FormBuilder, FormGroup } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatButtonToggleModule } from '@angular/material/button-toggle';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatTooltipModule } from '@angular/material/tooltip';
import { forkJoin } from 'rxjs';
import { SettingsService } from '../../core/services/settings.service';
import { PromptSetService } from '../../core/services/prompt-set.service';
import { PromptSet } from '../../core/models/prompt-set.model';
import { Provider } from '../../core/services/recommendation.service';

export interface SettingField {
  key: string;
  label: string;
  type: 'text' | 'password' | 'number' | 'textarea' | 'checkbox';
  /** Descriptive placeholder shown when no API default exists for this key. */
  placeholder?: string;
  /** True for API keys / secrets: no reset button, no default value. */
  isSecret?: boolean;
  /** True for user-curated lists with no meaningful default: shows a "Clear all" button instead of "Reset to default". */
  clearable?: boolean;
}

export interface SettingsGroup {
  title: string;
  fields: SettingField[];
}

export const SETTINGS_GROUPS: SettingsGroup[] = [
  {
    title: 'Gemini (Cosmic Voice)',
    fields: [
      { key: 'GEMINI_API_KEY',  label: 'API Key',  type: 'password', placeholder: 'Gemini API key', isSecret: true },
      { key: 'GEMINI_MODEL',    label: 'Model',    type: 'text' },
      { key: 'GEMINI_BASE_URL', label: 'Base URL', type: 'text' },
    ],
  },
  {
    title: 'Ollama (Inner Voices)',
    fields: [
      { key: 'OLLAMA_BASE_URL',      label: 'Base URL',            type: 'text' },
      { key: 'OLLAMA_WHISPER_MODEL', label: 'Inner Whisper model', type: 'text' },
      { key: 'OLLAMA_SHOUT_MODEL',   label: 'Inner Shout model',   type: 'text' },
    ],
  },
  {
    title: 'Last.fm (Album art)',
    fields: [
      { key: 'LASTFM_API_KEY',  label: 'API Key',  type: 'password', placeholder: 'Last.fm read API key', isSecret: true },
      { key: 'LASTFM_BASE_URL', label: 'Base URL', type: 'text' },
    ],
  },
  {
    title: 'Clementine',
    fields: [
      { key: 'CLEMENTINE_DB_PATH',         label: 'Database path',   type: 'text',   placeholder: 'Path to clementine.db copy' },
      { key: 'CLEMENTINE_EXE_PATH',        label: 'Executable path', type: 'text' },
      { key: 'CLEMENTINE_MATCH_THRESHOLD', label: 'Match threshold', type: 'number' },
    ],
  },
  {
    title: 'Recommendations',
    fields: [
      { key: 'RECOMMENDATION_MIN_TRACKS',               label: 'Min tracks',             type: 'number' },
      { key: 'RECOMMENDATION_MAX_TRACKS',               label: 'Max tracks',             type: 'number' },
      { key: 'RECOMMENDATION_SUGGESTION_CACHE_MINUTES', label: 'Suggestion cache (min)', type: 'number' },
      { key: 'RECOMMENDATION_HISTORY_MAX_ROWS',         label: 'History cap (rows)',     type: 'number' },
      { key: 'AUTO_SWITCH_TO_DISCUSS_AFTER_RECOMMENDATIONS', label: 'Auto-switch to Discuss mode after recommendations load', type: 'checkbox' },
    ],
  },
  {
    title: 'Session memory',
    fields: [
      { key: 'SESSION_MEMORY_SIZE',                    label: 'Memory size (replies)',      type: 'number' },
      { key: 'SESSION_DEFAULT_TRACK_DURATION_SECONDS', label: 'Default track duration (s)', type: 'number' },
    ],
  },
  {
    title: 'AI Settings',
    fields: [
      { key: 'DIARY_SYSTEM_INSTRUCTION',    label: 'Diary system instruction',   type: 'textarea' },
      { key: 'MOOD_ANNOTATION_POETIC',      label: 'Mood annotation: Poetic',      type: 'text' },
      { key: 'MOOD_ANNOTATION_HUMOROUS',    label: 'Mood annotation: Humorous',    type: 'text' },
      { key: 'MOOD_ANNOTATION_COSMIC',      label: 'Mood annotation: Cosmic',      type: 'text' },
      { key: 'MOOD_ANNOTATION_MINIMALIST',  label: 'Mood annotation: Minimalist',  type: 'text' },
      { key: 'MOOD_ANNOTATION_ROMANTIC',    label: 'Mood annotation: Romantic',    type: 'text' },
      { key: 'MOOD_ANNOTATION_CHAOTIC',     label: 'Mood annotation: Chaotic',     type: 'text' },
      { key: 'MOOD_ANNOTATION_NOIR',        label: 'Mood annotation: Noir',        type: 'text' },
      { key: 'MOOD_ANNOTATION_PSYCHEDELIC', label: 'Mood annotation: Psychedelic', type: 'text' },
    ],
  },
  {
    title: 'Personalization',
    fields: [
      {
        key: 'AVOIDED_ARTISTS',
        label: 'Avoid these artists (one per line)',
        type: 'textarea',
        placeholder: 'Enter artist names, one per line…',
        clearable: true,
      },
    ],
  },
];

const PROVIDER_KEY = 'reco-provider';

/** Keys of all boolean (checkbox) settings; stored in the DB as "true"/"false". */
const CHECKBOX_KEYS: ReadonlySet<string> = new Set(
  SETTINGS_GROUPS.flatMap(g => g.fields).filter(f => f.type === 'checkbox').map(f => f.key),
);

@Component({
  selector: 'app-settings-modal',
  standalone: true,
  imports: [
    FormsModule,
    ReactiveFormsModule,
    MatButtonModule,
    MatButtonToggleModule,
    MatCheckboxModule,
    MatDialogModule,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
    MatProgressSpinnerModule,
    MatTooltipModule,
  ],
  templateUrl: './settings-modal.component.html',
  styleUrl:    './settings-modal.component.scss',
})
export class SettingsModalComponent implements OnInit {
  protected form!: FormGroup;
  protected loading   = signal(true);
  protected saving    = signal(false);
  protected saveError = signal<string | null>(null);
  protected groups    = SETTINGS_GROUPS;
  protected defaults  = signal<Record<string, string>>({});

  // Provider toggle (localStorage-backed, takes effect immediately)
  protected provider = signal<Provider>(
    (localStorage.getItem(PROVIDER_KEY) as Provider) ?? 'gemini',
  );

  // Environmental context checkboxes (DB-persisted, saved with the form)
  protected useLocation = signal(false);
  protected useWeather  = signal(false);

  // Tracks which password fields are revealed
  protected revealed = signal<Record<string, boolean>>({});

  // ── Prompt set CRUD state ─────────────────────────────────────────────────
  protected psLoading      = signal(false);
  protected psSaving       = signal(false);
  protected psError        = signal<string | null>(null);
  protected editingId      = signal<number | null>(null);
  protected addingNew      = signal(false);
  protected editName       = signal('');
  protected editUseSession = signal(true);
  protected editPrompt     = signal('');

  constructor(
    private fb: FormBuilder,
    private settingsService: SettingsService,
    private promptSetService: PromptSetService,
    private dialogRef: MatDialogRef<SettingsModalComponent>,
  ) {}

  ngOnInit(): void {
    const controls: Record<string, string | boolean> = {};
    for (const group of SETTINGS_GROUPS) {
      for (const field of group.fields) {
        controls[field.key] = field.type === 'checkbox' ? false : '';
      }
    }
    this.form = this.fb.group(controls);

    this.psLoading.set(true);
    this.promptSetService.loadAll().subscribe({ error: () => {} });

    forkJoin({
      settings: this.settingsService.getSettings(),
      defaults: this.settingsService.getDefaults(),
    }).subscribe({
      next: ({ settings, defaults }) => {
        this.defaults.set(defaults);
        // Checkboxes start from the API default; a stored non-null value overrides it below.
        for (const key of CHECKBOX_KEYS) {
          this.form.get(key)?.setValue(defaults[key] === 'true');
        }
        for (const entry of settings.settings) {
          if (CHECKBOX_KEYS.has(entry.key)) {
            if (entry.value !== null) this.form.get(entry.key)?.setValue(entry.value === 'true');
          } else if (this.form.contains(entry.key)) {
            this.form.get(entry.key)?.setValue(entry.value ?? '');
          }
          if (entry.key === 'USE_USER_LOCATION')   this.useLocation.set(entry.value === 'true');
          if (entry.key === 'USE_CURRENT_WEATHER')  this.useWeather.set(entry.value === 'true');
        }
        this.loading.set(false);
        this.psLoading.set(false);
      },
      error: () => {
        this.loading.set(false);
        this.psLoading.set(false);
      },
    });
  }

  protected selectProvider(p: Provider): void {
    this.provider.set(p);
    localStorage.setItem(PROVIDER_KEY, p);
  }

  // Returns the currently configured model label for provider buttons
  protected modelLabel(key: string, fallback: string): string {
    const v = (this.form.get(key)?.value as string)?.trim();
    return v || fallback;
  }

  protected isRevealed(key: string): boolean {
    return this.revealed()[key] ?? false;
  }

  protected toggleReveal(key: string): void {
    this.revealed.update(prev => ({ ...prev, [key]: !prev[key] }));
  }

  protected fieldType(field: SettingField): string {
    if (field.type === 'password') return this.isRevealed(field.key) ? 'text' : 'password';
    return 'text';
  }

  /** Effective placeholder: API-loaded default takes precedence over static definition. */
  protected placeholderFor(field: SettingField): string {
    return this.defaults()[field.key] ?? field.placeholder ?? '';
  }

  protected resetField(key: string): void {
    const def = this.defaults()[key];
    if (def !== undefined) {
      this.form.get(key)?.setValue(CHECKBOX_KEYS.has(key) ? def === 'true' : def);
    }
  }

  protected clearField(key: string): void {
    this.form.get(key)?.setValue('');
  }

  // ── Prompt Set CRUD ───────────────────────────────────────────────────────

  protected get promptSets() { return this.promptSetService.promptSets; }

  protected startEdit(ps: PromptSet): void {
    this.editingId.set(ps.id);
    this.editName.set(ps.name);
    this.editUseSession.set(ps.useSession);
    this.editPrompt.set(ps.recommendationPrompt);
    this.addingNew.set(false);
    this.psError.set(null);
  }

  protected cancelEdit(): void {
    this.editingId.set(null);
    this.addingNew.set(false);
    this.psError.set(null);
  }

  protected startAdd(): void {
    this.addingNew.set(true);
    this.editingId.set(null);
    this.editName.set('');
    this.editUseSession.set(true);
    this.editPrompt.set('');
    this.psError.set(null);
  }

  protected saveEdit(id: number): void {
    const name = this.editName().trim();
    if (!name) { this.psError.set('Name is required.'); return; }
    this.psSaving.set(true);
    this.psError.set(null);
    this.promptSetService.update(id, { name, useSession: this.editUseSession(), recommendationPrompt: this.editPrompt() })
      .subscribe({
        next: () => { this.psSaving.set(false); this.editingId.set(null); },
        error: (err) => {
          this.psSaving.set(false);
          this.psError.set(err?.error?.error ?? 'Could not save.');
        },
      });
  }

  protected saveNew(): void {
    const name = this.editName().trim();
    if (!name) { this.psError.set('Name is required.'); return; }
    this.psSaving.set(true);
    this.psError.set(null);
    this.promptSetService.create({ name, useSession: this.editUseSession(), recommendationPrompt: this.editPrompt() })
      .subscribe({
        next: () => { this.psSaving.set(false); this.addingNew.set(false); },
        error: (err) => {
          this.psSaving.set(false);
          this.psError.set(err?.error?.error ?? 'Could not create.');
        },
      });
  }

  protected deletePromptSet(ps: PromptSet): void {
    if (!confirm(`Delete prompt set "${ps.name}"? This cannot be undone.`)) return;
    this.promptSetService.delete(ps.id).subscribe({ error: () => {} });
  }

  protected save(): void {
    if (this.saving()) return;
    this.saving.set(true);
    this.saveError.set(null);

    const payload: Record<string, string | null> = {};
    const raw = this.form.value as Record<string, string | boolean>;
    for (const key of Object.keys(raw)) {
      const value = raw[key];
      if (typeof value === 'boolean') {
        payload[key] = value ? 'true' : 'false';
      } else {
        payload[key] = value.trim() === '' ? null : value.trim();
      }
    }

    // Environmental context toggles — always stored as explicit "true"/"false"
    payload['USE_USER_LOCATION']  = this.useLocation()  ? 'true' : 'false';
    payload['USE_CURRENT_WEATHER'] = this.useWeather() ? 'true' : 'false';

    this.settingsService.updateSettings({ settings: payload }).subscribe({
      next: () => {
        this.saving.set(false);
        this.dialogRef.close(true);
      },
      error: () => {
        this.saving.set(false);
        this.saveError.set('Could not save settings. Please try again.');
      },
    });
  }

  protected cancel(): void {
    this.dialogRef.close(false);
  }
}
