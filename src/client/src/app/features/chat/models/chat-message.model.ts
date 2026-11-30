import { Mood } from '../../../core/models/mood';

export interface ChatMessage {
  role: 'user' | 'model';
  text: string;
  timestamp: Date;
  eventId?: number;
  hasSuggestions?: boolean;
  mood?: Mood;
}
