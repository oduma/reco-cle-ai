import { Injectable, inject, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';

interface EnvironmentalContextResponse {
  locationLabel: string | null;
  locationContext: string | null;
  weatherContext: string | null;
}

@Injectable({ providedIn: 'root' })
export class GeoWeatherService {
  private readonly http = inject(HttpClient);

  readonly locationLabel   = signal<string | null>(null);
  readonly locationContext = signal<string | null>(null);
  readonly weatherContext  = signal<string | null>(null);

  constructor() {
    this.http.get<EnvironmentalContextResponse>('/api/environment/context').subscribe({
      next: (response) => {
        this.locationLabel.set(response.locationLabel ?? null);
        this.locationContext.set(response.locationContext ?? null);
        this.weatherContext.set(response.weatherContext ?? null);
      },
      error: () => {
        // Silently fail — app works without environmental context
      },
    });
  }
}
