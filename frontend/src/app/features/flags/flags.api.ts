import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import {
  CreateFlagRequest,
  FeatureFlag,
  FlagEnvironment,
  FlagEvaluation,
  FlagFilter,
  UpdateFlagRequest,
} from './flag.models';

/** Thin HTTP client for the Flags API. No state, no error handling: that's the store's job. */
@Injectable({ providedIn: 'root' })
export class FlagsApi {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/flags';

  list(filter: FlagFilter): Observable<FeatureFlag[]> {
    let params = new HttpParams();
    if (filter.environment) {
      params = params.set('environment', filter.environment);
    }
    if (filter.search.trim()) {
      params = params.set('search', filter.search.trim());
    }
    return this.http.get<FeatureFlag[]>(this.baseUrl, { params });
  }

  get(id: string): Observable<FeatureFlag> {
    return this.http.get<FeatureFlag>(`${this.baseUrl}/${id}`);
  }

  create(request: CreateFlagRequest): Observable<FeatureFlag> {
    return this.http.post<FeatureFlag>(this.baseUrl, request);
  }

  update(id: string, request: UpdateFlagRequest): Observable<FeatureFlag> {
    return this.http.put<FeatureFlag>(`${this.baseUrl}/${id}`, request);
  }

  delete(id: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${id}`);
  }

  evaluate(key: string, environment: FlagEnvironment, subject: string): Observable<FlagEvaluation> {
    const params = new HttpParams().set('environment', environment).set('subject', subject);
    return this.http.get<FlagEvaluation>(`${this.baseUrl}/evaluate/${encodeURIComponent(key)}`, { params });
  }
}
