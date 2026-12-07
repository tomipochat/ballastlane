import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { FlagsApi } from './flags.api';
import { aFlag } from './testing';

describe('FlagsApi', () => {
  let api: FlagsApi;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    api = TestBed.inject(FlagsApi);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('list sends only the filters that are set', () => {
    api.list({ environment: null, search: '  ' }).subscribe();
    expect(http.expectOne('/api/flags').request.params.keys()).toEqual([]);

    api.list({ environment: 'Staging', search: ' check ' }).subscribe();
    const request = http.expectOne((r) => r.url === '/api/flags');
    expect(request.request.params.get('environment')).toBe('Staging');
    expect(request.request.params.get('search')).toBe('check');
  });

  it('maps CRUD calls to the right verbs and urls', () => {
    const flag = aFlag();
    const body = { name: 'N', description: null, isEnabled: true, rolloutPercentage: 10 };

    api.get('f1').subscribe();
    expect(http.expectOne({ method: 'GET', url: '/api/flags/f1' })).toBeTruthy();

    api.create({ ...body, key: 'k-1', environment: 'Development' }).subscribe();
    expect(http.expectOne({ method: 'POST', url: '/api/flags' }).request.body.key).toBe('k-1');

    api.update('f1', body).subscribe();
    expect(http.expectOne({ method: 'PUT', url: '/api/flags/f1' }).request.body).toEqual(body);

    api.delete(flag.id).subscribe();
    expect(http.expectOne({ method: 'DELETE', url: '/api/flags/f1' })).toBeTruthy();
  });

  it('evaluate calls the public endpoint with environment and subject', () => {
    api.evaluate('dark-mode', 'Production', 'user-42').subscribe();

    const request = http.expectOne((r) => r.url === '/api/flags/evaluate/dark-mode');
    expect(request.request.params.get('environment')).toBe('Production');
    expect(request.request.params.get('subject')).toBe('user-42');
  });
});
