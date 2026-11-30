import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatSelectModule } from '@angular/material/select';
import { MatTooltipModule } from '@angular/material/tooltip';
import { PromptSet } from '../../../core/models/prompt-set.model';

/**
 * Presentational app header: branding, location, prompt-set selector,
 * session-memory widget and the diary / settings entry points.
 */
@Component({
  selector: 'app-chat-header',
  standalone: true,
  imports: [MatButtonModule, MatFormFieldModule, MatIconModule, MatSelectModule, MatTooltipModule],
  templateUrl: './chat-header.component.html',
  styleUrl: './chat-header.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ChatHeaderComponent {
  readonly locationLabel       = input<string | null>(null);
  readonly promptSets          = input<PromptSet[]>([]);
  readonly activePromptSetName = input<string | null>(null);
  readonly memoryUsed          = input(0);
  readonly memoryTotal         = input(0);
  readonly sessionDisabled     = input(false);

  readonly promptSetChanged    = output<string>();
  readonly bustMemoryClicked   = output<void>();
  readonly openDiaryClicked    = output<void>();
  readonly openSettingsClicked = output<void>();

  protected readonly memoryFill = computed(() =>
    this.memoryTotal() > 0 ? this.memoryUsed() / this.memoryTotal() : 0
  );
  protected readonly memoryHigh = computed(() => this.memoryFill() > 0.8);
}
