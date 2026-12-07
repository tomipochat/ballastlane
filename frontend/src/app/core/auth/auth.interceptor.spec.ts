import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { authInterceptor } from './auth.interceptor';
import { AuthService } from './auth.service';

describe('authInterceptor', () => {
  let http: HttpClient;
  let backend: HttpTestingController;
  const auth = { token: vi.fn<() => string | null>(), logout: vi.fn() };

  beforeEach(() => {
    auth.token.mockReset();
    auth.logout.mockReset();
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
        { provide: AuthService, useValue: auth },
        { provide: Router, useValue: { url: '/flags' } },
      ],
    });
    http = TestBed.inject(HttpClient);
    backend = TestBed.inject(HttpTestingController);
  });

  afterEach(() => backend.verify());

  it('adds the bearer token to API calls', () => {
    auth.token.mockReturnValue('jwt-token');

    http.get('/api/flags').subscribe();

    expect(backend.expectOne('/api/flags').request.headers.get('Authorization')).toBe('Bearer jwt-token');
  });

  it('does not leak the token to other hosts', () => {
    auth.token.mockReturnValue('jwt-token');

    http.get('https://example.com/data').subscribe();

    expect(backend.expectOne('https://example.com/data').request.headers.has('Authorization')).toBe(false);
  });

  it('sends no header when signed out', () => {
    auth.token.mockReturnValue(null);

    http.get('/api/flags').subscribe();

    expect(backend.expectOne('/api/flags').request.headers.has('Authorization')).toBe(false);
  });

  it('logs out on 401 from a protected endpoint and still propagates the error', () => {
    auth.token.mockReturnValue('expired');
    let status = 0;

    http.get('/api/flags').subscribe({ error: (e) => (status = e.status) });
    backend.expectOne('/api/flags').flush(null, { status: 401, statusText: 'Unauthorized' });

    expect(status).toBe(401);
    expect(auth.logout).toHaveBeenCalledWith({ returnUrl: '/flags' });
  });

  it('does not log out on 401 from login (wrong password)', () => {
    auth.token.mockReturnValue(null);

    http.post('/api/auth/login', {}).subscribe({ error: () => undefined });
    backend.expectOne('/api/auth/login').flush(null, { status: 401, statusText: 'Unauthorized' });

    expect(auth.logout).not.toHaveBeenCalled();
  });
});
