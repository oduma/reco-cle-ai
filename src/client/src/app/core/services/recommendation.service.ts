import { Injectable } from '@angular/core';
import { HttpClient, HttpContext } from '@angular/common/http';
import { Observable } from 'rxjs';
import { RETRY_ON_502 } from '../interceptors/retry-502.interceptor';
import { ChatMode } from '../models/chat-mode';

export interface TrackSuggestion {
  title: string;
  artist: string;
  album: string | null;
  inLocalLibrary: boolean;
  filePath?: string;
  albumArtUrl?: string | null;
  durationSeconds?: number | null;
}

export interface ActiveTrack {
  title: string;
  artist: string;
  album: string | null;
}

export type Provider = 'gemini' | 'inner-whisper' | 'inner-shout';

export interface RecommendationRequest {
  prompt: string;
  provider: Provider;
  mood?: string;
  locationContext?: string | null;
  weatherContext?: string | null;
  promptSetName?: string | null;
  mode?: ChatMode;
  activeTracks?: ActiveTrack[] | null;
}

export interface RecommendationResponse {
  narrative: string;
  suggestions: TrackSuggestion[];
  message: string | null;
  providerUsed: string;
  usedFallback: boolean;
  aiReplyEventId: number;
  mode: ChatMode;
}

@Injectable({ providedIn: 'root' })
export class RecommendationService {
  constructor(private http: HttpClient) {}

  getRecommendations(
    prompt: string,
    provider: Provider = 'gemini',
    mood: string = 'normal',
    locationContext?: string | null,
    weatherContext?: string | null,
    promptSetName?: string | null,
    mode: ChatMode = 'recommend',
    activeTracks?: ActiveTrack[] | null,
  ): Observable<RecommendationResponse> {
    return this.http.post<RecommendationResponse>('/api/recommendations', {
      prompt,
      provider,
      mood,
      locationContext: locationContext ?? null,
      weatherContext:  weatherContext  ?? null,
      promptSetName:   promptSetName   ?? null,
      mode,
      activeTracks:    activeTracks    ?? null,
    } satisfies RecommendationRequest, {
      context: new HttpContext().set(RETRY_ON_502, true),
    });
  }
}
