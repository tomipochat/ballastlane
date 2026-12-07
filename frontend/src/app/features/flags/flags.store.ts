import { Injectable, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { EMPTY, Observable, Subject, catchError, finalize, map, switchMap, tap } from 'rxjs';
import { ApiError, toApiError } from '../../core/http/api-error';
import {
  CreateFlagRequest,
  FeatureFlag,
  FlagEnvironment,
  FlagFilter,
  UpdateFlagRequest,
} from './flag.models';
import { FlagsApi } from './flags.api';

interface FlagsState {
  flags: FeatureFlag[];
  filter: FlagFilter;
  loading: boolean;
  loadError: ApiError | null;
  pendingIds: ReadonlySet<string>;
}

const initialState: FlagsState = {
  flags: [],
  filter: { environment: null, search: '' },
  loading: false,
  loadError: null,
  pendingIds: new Set(),
};

/**
 * State for the flags page, exposed as read-only signals. Provided at page level, so it lives
 * and dies with the page. Mutations return Observables so callers (dialogs) can react to the
 * outcome, e.g. show server validation errors next to the right field.
 */
@Injectable()
export class FlagsStore {
  private readonly api = inject(FlagsApi);
  private readonly state = signal<FlagsState>(initialState);
  private readonly reload$ = new Subject<void>();

  readonly flags = computed(() => this.state().flags);
  readonly filter = computed(() => this.state().filter);
  readonly loading = computed(() => this.state().loading);
  readonly loadError = computed(() => this.state().loadError);
  readonly pendingIds = computed(() => this.state().pendingIds);
  readonly summary = computed(() => {
    const flags = this.flags();
    return {
      total: flags.length,
      enabled: flags.filter((f) => f.isEnabled).length,
      liveInProduction: flags.filter((f) => f.environment === 'Production' && f.isEnabled).length,
    };
  });

  constructor() {
    // switchMap drops stale responses when filters change faster than the API answers.
    this.reload$
      .pipe(
        tap(() => this.patch({ loading: true, loadError: null })),
        switchMap(() =>
          this.api.list(this.filter()).pipe(
            catchError((error: unknown) => {
              this.patch({ loading: false, loadError: toApiError(error) });
              return EMPTY;
            }),
          ),
        ),
        takeUntilDestroyed(),
      )
      .subscribe((flags) => this.patch({ flags, loading: false }));
  }

  load(): void {
    this.reload$.next();
  }

  setEnvironment(environment: FlagEnvironment | null): void {
    this.patch({ filter: { ...this.filter(), environment } });
    this.load();
  }

  setSearch(search: string): void {
    this.patch({ filter: { ...this.filter(), search } });
    this.load();
  }

  create(request: CreateFlagRequest): Observable<FeatureFlag> {
    // Reload rather than insert locally: the server decides ordering and filter membership.
    return this.api.create(request).pipe(tap(() => this.load()));
  }

  update(id: string, request: UpdateFlagRequest): Observable<FeatureFlag> {
    return this.withPending(id, this.api.update(id, request).pipe(tap((flag) => this.replace(flag))));
  }

  toggle(flag: FeatureFlag): Observable<FeatureFlag> {
    return this.update(flag.id, {
      name: flag.name,
      description: flag.description,
      isEnabled: !flag.isEnabled,
      rolloutPercentage: flag.rolloutPercentage,
    });
  }

  remove(flag: FeatureFlag): Observable<void> {
    return this.withPending(
      flag.id,
      this.api.delete(flag.id).pipe(
        tap(() => this.patch({ flags: this.flags().filter((f) => f.id !== flag.id) })),
        map(() => undefined),
      ),
    );
  }

  private replace(updated: FeatureFlag): void {
    this.patch({ flags: this.flags().map((f) => (f.id === updated.id ? updated : f)) });
  }

  private withPending<T>(id: string, source: Observable<T>): Observable<T> {
    this.setPending(id, true);
    return source.pipe(finalize(() => this.setPending(id, false)));
  }

  private setPending(id: string, pending: boolean): void {
    const ids = new Set(this.pendingIds());
    if (pending) {
      ids.add(id);
    } else {
      ids.delete(id);
    }
    this.patch({ pendingIds: ids });
  }

  private patch(partial: Partial<FlagsState>): void {
    this.state.update((state) => ({ ...state, ...partial }));
  }
}
