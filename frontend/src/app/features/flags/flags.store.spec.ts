import { HttpErrorResponse } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { Subject, of, throwError } from 'rxjs';
import { FeatureFlag, FlagFilter } from './flag.models';
import { FlagsApi } from './flags.api';
import { FlagsStore } from './flags.store';
import { aFlag } from './testing';

describe('FlagsStore', () => {
  let api: {
    list: ReturnType<typeof vi.fn>;
    create: ReturnType<typeof vi.fn>;
    update: ReturnType<typeof vi.fn>;
    delete: ReturnType<typeof vi.fn>;
  };
  let store: FlagsStore;

  beforeEach(() => {
    api = { list: vi.fn(() => of([])), create: vi.fn(), update: vi.fn(), delete: vi.fn() };
    TestBed.configureTestingModule({ providers: [FlagsStore, { provide: FlagsApi, useValue: api }] });
    store = TestBed.inject(FlagsStore);
  });

  it('load fetches flags with the current filter', () => {
    const flags = [aFlag()];
    api.list.mockReturnValue(of(flags));

    store.load();

    expect(api.list).toHaveBeenCalledWith({ environment: null, search: '' });
    expect(store.flags()).toEqual(flags);
    expect(store.loading()).toBe(false);
  });

  it('exposes loading while the request is in flight', () => {
    const response = new Subject<FeatureFlag[]>();
    api.list.mockReturnValue(response);

    store.load();
    expect(store.loading()).toBe(true);

    response.next([]);
    expect(store.loading()).toBe(false);
  });

  it('changing filters reloads with the new values', () => {
    store.setEnvironment('Production');
    store.setSearch('dark');

    expect(api.list).toHaveBeenLastCalledWith({ environment: 'Production', search: 'dark' } satisfies FlagFilter);
    expect(store.filter()).toEqual({ environment: 'Production', search: 'dark' });
  });

  it('drops stale list responses when filters change quickly', () => {
    const slow = new Subject<FeatureFlag[]>();
    api.list.mockReturnValueOnce(slow).mockReturnValueOnce(of([aFlag({ id: 'fresh' })]));

    store.load();
    store.setSearch('x');
    slow.next([aFlag({ id: 'stale' })]);

    expect(store.flags().map((f) => f.id)).toEqual(['fresh']);
  });

  it('records a load error and recovers on retry', () => {
    api.list.mockReturnValueOnce(throwError(() => new HttpErrorResponse({ status: 0 })));
    store.load();
    expect(store.loadError()?.message).toContain('Cannot reach the server');

    api.list.mockReturnValueOnce(of([aFlag()]));
    store.load();
    expect(store.loadError()).toBeNull();
    expect(store.flags()).toHaveLength(1);
  });

  it('summary counts enabled and live production flags', () => {
    api.list.mockReturnValue(
      of([
        aFlag({ id: '1', environment: 'Production', isEnabled: true }),
        aFlag({ id: '2', environment: 'Production', isEnabled: false }),
        aFlag({ id: '3', environment: 'Staging', isEnabled: true }),
      ]),
    );

    store.load();

    expect(store.summary()).toEqual({ total: 3, enabled: 2, liveInProduction: 1 });
  });

  it('create reloads the list so server ordering and filters apply', () => {
    api.create.mockReturnValue(of(aFlag()));

    store.create({ key: 'k-1', name: 'K', description: null, environment: 'Development', isEnabled: false, rolloutPercentage: 0 }).subscribe();

    expect(api.list).toHaveBeenCalledTimes(1);
  });

  it('toggle sends the flipped state, replaces the flag and tracks it as pending meanwhile', () => {
    const flag = aFlag({ isEnabled: false, rolloutPercentage: 30 });
    api.list.mockReturnValue(of([flag]));
    store.load();
    const response = new Subject<FeatureFlag>();
    api.update.mockReturnValue(response);

    store.toggle(flag).subscribe();
    expect(api.update).toHaveBeenCalledWith('f1', {
      name: flag.name,
      description: flag.description,
      isEnabled: true,
      rolloutPercentage: 30,
    });
    expect(store.pendingIds().has('f1')).toBe(true);

    response.next({ ...flag, isEnabled: true });
    response.complete();
    expect(store.flags()[0].isEnabled).toBe(true);
    expect(store.pendingIds().has('f1')).toBe(false);
  });

  it('a rejected toggle leaves the flag untouched and clears pending', () => {
    const flag = aFlag({ environment: 'Production', isEnabled: false });
    api.list.mockReturnValue(of([flag]));
    store.load();
    api.update.mockReturnValue(throwError(() => new HttpErrorResponse({ status: 422 })));

    store.toggle(flag).subscribe({ error: () => undefined });

    expect(store.flags()[0]).toEqual(flag);
    expect(store.pendingIds().size).toBe(0);
  });

  it('remove deletes the flag locally once the API confirms', () => {
    api.list.mockReturnValue(of([aFlag({ id: 'a' }), aFlag({ id: 'b' })]));
    store.load();
    api.delete.mockReturnValue(of(undefined));

    store.remove(aFlag({ id: 'a' })).subscribe();

    expect(store.flags().map((f) => f.id)).toEqual(['b']);
  });
});
