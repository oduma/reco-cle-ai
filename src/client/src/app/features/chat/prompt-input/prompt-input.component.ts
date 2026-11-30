import {
  AfterViewInit,
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  OnDestroy,
  effect,
  input,
  output,
  signal,
  viewChild,
} from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatMenuModule } from '@angular/material/menu';

const HISTORY_LIMIT = 50;

/**
 * Prompt entry: text field with terminal-style ArrowUp/ArrowDown history,
 * try-line suggestions menu, send FAB and auto-focus after each response.
 */
@Component({
  selector: 'app-prompt-input',
  standalone: true,
  imports: [MatButtonModule, MatFormFieldModule, MatIconModule, MatInputModule, MatMenuModule],
  templateUrl: './prompt-input.component.html',
  styleUrl: './prompt-input.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PromptInputComponent implements AfterViewInit, OnDestroy {
  readonly loading  = input(false);
  readonly tryLines = input<string[]>([]);

  readonly promptSubmitted = output<string>();

  private readonly promptInput = viewChild.required<ElementRef<HTMLInputElement>>('promptInput');

  protected readonly prompt = signal('');

  // Prompt history (terminal-style up/down navigation)
  protected promptHistory: string[] = [];
  protected historyIndex = -1;
  protected currentDraft = '';

  private wasLoading = false;
  private focusTimeout?: ReturnType<typeof setTimeout>;

  constructor() {
    effect(() => {
      const loading = this.loading();
      if (this.wasLoading && !loading) this.scheduleFocus();
      this.wasLoading = loading;
    });
  }

  ngAfterViewInit(): void {
    this.scheduleFocus();
  }

  ngOnDestroy(): void {
    clearTimeout(this.focusTimeout);
  }

  protected send(): void {
    const text = this.prompt().trim();
    if (!text || this.loading()) return;

    if (this.promptHistory[this.promptHistory.length - 1] !== text) {
      this.promptHistory.push(text);
      if (this.promptHistory.length > HISTORY_LIMIT) this.promptHistory.shift();
    }
    this.historyIndex = -1;
    this.currentDraft = '';

    this.prompt.set('');
    this.promptSubmitted.emit(text);
  }

  protected onKeydown(event: KeyboardEvent): void {
    if (event.key === 'Enter' && !event.shiftKey) {
      event.preventDefault();
      this.send();
      return;
    }

    if (event.key === 'ArrowUp') {
      if (this.promptHistory.length === 0) return;
      event.preventDefault();
      if (this.historyIndex === -1) {
        this.currentDraft = this.prompt();
      }
      this.historyIndex = this.historyIndex === -1
        ? this.promptHistory.length - 1
        : Math.max(0, this.historyIndex - 1);
      this.prompt.set(this.promptHistory[this.historyIndex]);
      return;
    }

    if (event.key === 'ArrowDown') {
      if (this.historyIndex === -1) return;
      event.preventDefault();
      this.historyIndex++;
      if (this.historyIndex >= this.promptHistory.length) {
        this.historyIndex = -1;
        this.prompt.set(this.currentDraft);
      } else {
        this.prompt.set(this.promptHistory[this.historyIndex]);
      }
    }
  }

  protected updatePrompt(event: Event): void {
    this.historyIndex = -1;
    this.prompt.set((event.target as HTMLInputElement).value);
  }

  protected selectSuggestion(text: string): void {
    this.prompt.set(text);
    this.send();
  }

  /** Deferred so focus lands after the input is re-enabled (avoids NG0100). */
  private scheduleFocus(): void {
    this.focusTimeout = setTimeout(() => this.promptInput().nativeElement.focus(), 0);
  }
}
