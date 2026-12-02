import { Mood } from '../../../core/models/mood';
import { ChatMode } from '../../../core/models/chat-mode';

export interface ChatMessage {
  role: 'user' | 'model';
  text: string;
  timestamp: Date;
  eventId?: number;
  hasSuggestions?: boolean;
  mood?: Mood;
  mode?: ChatMode;
}
