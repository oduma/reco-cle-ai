import {
  AfterViewChecked,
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
import { MatIconModule } from '@angular/material/icon';
import { MatTooltipModule } from '@angular/material/tooltip';
import { MoodPickerComponent } from '../mood-picker/mood-picker.component';
import { BoldMarkdownPipe } from '../../../core/pipes/bold-markdown.pipe';
import { Mood } from '../../../core/models/mood';
import type { ChatMessage } from '../models/chat-message.model';

/**
 * Conversation feed: empty state, user/model bubbles, loading bubble and error
 * banner. Owns auto-scroll and Show More / Show Less truncation of tall model
 * bubbles (measured once per bubble, re-evaluated on resize).
 */
@Component({
  selector: 'app-message-list',
  standalone: true,
  imports: [MatButtonModule, MatIconModule, MatTooltipModule, MoodPickerComponent, BoldMarkdownPipe],
  templateUrl: './message-list.component.html',
  styleUrl: './message-list.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class MessageListComponent implements AfterViewInit, AfterViewChecked, OnDestroy {
  readonly messages         = input<ChatMessage[]>([]);
  readonly loading          = input(false);
  readonly loadingPhrase    = input('');
  readonly retryNotice      = input<string | null>(null);
  readonly error            = input<string | null>(null);
  readonly errorIsRateLimit = input(false);
  readonly activeReplyId    = input<number | null>(null);
  readonly displayHint      = input('');

  readonly moodSelected  = output<{ mood: Mood; message: ChatMessage }>();
  readonly activateReply = output<number>();

  private readonly messageList = viewChild.required<ElementRef<HTMLElement>>('messageList');

  // Show More / Show Less bubble truncation
  protected readonly truncatedBubbles = signal<Set<number>>(new Set());
  protected readonly expandedBubbles  = signal<Set<number>>(new Set());
  private readonly bubbleNaturalHeights = new Map<number, number>();
  private resizeObserver?: ResizeObserver;

  private previousMessages: ChatMessage[] = [];
  private previousLoading = false;
  private shouldScroll = false;

  constructor() {
    effect(() => {
      const msgs = this.messages();
      const prev = this.previousMessages;
      this.previousMessages = msgs;
      // Anything other than an append (cleared, replaced, rehydrated) invalidates cached measurements.
      if (!prev.every((m, i) => msgs[i] === m)) this.resetTruncation();
      if (msgs.length > prev.length) this.shouldScroll = true;
    });

    effect(() => {
      const loading = this.loading();
      if (loading && !this.previousLoading) this.shouldScroll = true;
      this.previousLoading = loading;
    });
  }

  ngAfterViewInit(): void {
    if (typeof ResizeObserver !== 'undefined') {
      this.resizeObserver = new ResizeObserver(() => this.recomputeTruncation());
      this.resizeObserver.observe(this.messageList().nativeElement);
    }
  }

  ngAfterViewChecked(): void {
    if (this.shouldScroll) {
      this.shouldScroll = false;
      this.scrollToBottom();
    }
    // Measure after the browser has laid out the freshly rendered bubbles.
    Promise.resolve().then(() => this.measureNewBubbles());
  }

  ngOnDestroy(): void {
    this.resizeObserver?.disconnect();
  }

  protected isDiscuss(msg: ChatMessage): boolean {
    return msg.mode === 'discuss';
  }

  /** Rewind only applies to Recommend replies that produced suggestions and aren't already active. */
  protected canRewind(msg: ChatMessage): boolean {
    return Boolean(msg.hasSuggestions)
      && !this.isDiscuss(msg)
      && msg.eventId !== undefined
      && msg.eventId !== this.activeReplyId();
  }

  protected isTruncated(index: number): boolean {
    return this.truncatedBubbles().has(index) && !this.expandedBubbles().has(index);
  }

  protected showToggle(index: number): boolean {
    return this.truncatedBubbles().has(index);
  }

  protected toggleExpand(index: number): void {
    this.expandedBubbles.update(s => {
      const next = new Set(s);
      if (next.has(index)) next.delete(index); else next.add(index);
      return next;
    });
  }

  protected formatMessageTime(ts: Date): string {
    const now = new Date();
    const pad = (n: number) => n.toString().padStart(2, '0');
    const hm = `${pad(ts.getHours())}:${pad(ts.getMinutes())}`;
    if (ts.toDateString() === now.toDateString()) return hm;
    return `${pad(ts.getDate())}/${pad(ts.getMonth() + 1)}/${ts.getFullYear()} ${hm}`;
  }

  private resetTruncation(): void {
    this.bubbleNaturalHeights.clear();
    this.truncatedBubbles.set(new Set());
    this.expandedBubbles.set(new Set());
  }

  private measureNewBubbles(): void {
    let changed = false;
    this.messageList().nativeElement.querySelectorAll<HTMLElement>('[data-msg-index]').forEach(el => {
      const idx = Number(el.dataset['msgIndex']);
      if (this.bubbleNaturalHeights.has(idx)) return;
      this.bubbleNaturalHeights.set(idx, el.scrollHeight);
      changed = true;
    });
    if (changed) this.recomputeTruncation();
  }

  /** Only model bubbles carry data-msg-index, so every cached height belongs to a model reply. */
  private recomputeTruncation(): void {
    const threshold = window.innerHeight * 0.5;
    const truncated = new Set<number>();
    for (const [idx, h] of this.bubbleNaturalHeights) {
      if (h > threshold) truncated.add(idx);
    }
    // Keep the same Set instance when nothing changed.
    if (!MessageListComponent.setsEqual(truncated, this.truncatedBubbles())) {
      this.truncatedBubbles.set(truncated);
    }
  }

  private static setsEqual(a: Set<number>, b: Set<number>): boolean {
    if (a.size !== b.size) return false;
    for (const v of a) if (!b.has(v)) return false;
    return true;
  }

  private scrollToBottom(): void {
    const el = this.messageList().nativeElement;
    el.scrollTop = el.scrollHeight;
  }
}
