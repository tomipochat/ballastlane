import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { LoginResponse } from './auth.models';
import { AuthService, SESSION_STORAGE_KEY } from './auth.service';

export function fakeSession(overrides: Partial<LoginResponse> = {}): LoginResponse {
  return {
    accessToken: 'jwt-token',
    expiresAt: new Date(Date.now() + 60 * 60 * 1000).toISOString(),
    user: { id: 'u1', username: 'demo', email: 'demo@example.com', createdAt: '2026-01-01T00:00:00Z' },
    ...overrides,
  };
}

describe('AuthService', () => {
  let http: HttpTestingController;
  let router: { navigate: ReturnType<typeof vi.fn> };

  function createService(): AuthService {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), { provide: Router, useValue: router }],
    });
    http = TestBed.inject(HttpTestingController);
    return TestBed.inject(AuthService);
  }

  beforeEach(() => {
    localStorage.clear();
    router = { navigate: vi.fn().mockResolvedValue(true) };
  });

  afterEach(() => http.verify());

  it('starts signed out when nothing is stored', () => {
    const auth = createService();

    expect(auth.isAuthenticated()).toBe(false);
    expect(auth.user()).toBeNull();
    expect(auth.token()).toBeNull();
  });

  it('login stores the session and exposes the user and token', () => {
    const auth = createService();
    const session = fakeSession();
    let loggedInAs = '';

    auth.login({ username: 'demo', password: 'Demo1234!' }).subscribe((user) => (loggedInAs = user.username));
    const request = http.expectOne('/api/auth/login');
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual({ username: 'demo', password: 'Demo1234!' });
    request.flush(session);

    expect(loggedInAs).toBe('demo');
    expect(auth.isAuthenticated()).toBe(true);
    expect(auth.token()).toBe('jwt-token');
    expect(JSON.parse(localStorage.getItem(SESSION_STORAGE_KEY)!)).toEqual(session);
  });

  it('restores a stored session after a page reload', () => {
    localStorage.setItem(SESSION_STORAGE_KEY, JSON.stringify(fakeSession()));

    const auth = createService();

    expect(auth.isAuthenticated()).toBe(true);
    expect(auth.user()?.username).toBe('demo');
  });

  it('treats an expired session as signed out', () => {
    localStorage.setItem(SESSION_STORAGE_KEY, JSON.stringify(fakeSession({ expiresAt: '2000-01-01T00:00:00Z' })));

    const auth = createService();

    expect(auth.isAuthenticated()).toBe(false);
    expect(auth.token()).toBeNull();
  });

  it('ignores corrupted storage', () => {
    localStorage.setItem(SESSION_STORAGE_KEY, '{not json');

    expect(createService().isAuthenticated()).toBe(false);
  });

  it('register posts the new account', () => {
    const auth = createService();

    auth.register({ username: 'jane', email: 'jane@example.com', password: 'Passw0rd!' }).subscribe();

    const request = http.expectOne('/api/auth/register');
    expect(request.request.body).toEqual({ username: 'jane', email: 'jane@example.com', password: 'Passw0rd!' });
    request.flush(fakeSession().user);
  });

  it('logout clears the session and returns to login with the return url', () => {
    localStorage.setItem(SESSION_STORAGE_KEY, JSON.stringify(fakeSession()));
    const auth = createService();

    auth.logout({ returnUrl: '/flags' });

    expect(auth.isAuthenticated()).toBe(false);
    expect(localStorage.getItem(SESSION_STORAGE_KEY)).toBeNull();
    expect(router.navigate).toHaveBeenCalledWith(['/login'], { queryParams: { returnUrl: '/flags' } });
  });
});
