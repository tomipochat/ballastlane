import { TestBed } from '@angular/core/testing';
import { ActivatedRouteSnapshot, Router, RouterStateSnapshot, UrlTree, provideRouter } from '@angular/router';
import { authGuard, guestGuard } from './auth.guards';
import { AuthService } from './auth.service';

describe('auth guards', () => {
  const auth = { isAuthenticated: vi.fn<() => boolean>() };
  const route = {} as ActivatedRouteSnapshot;
  const state = { url: '/flags?environment=Staging' } as RouterStateSnapshot;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideRouter([]), { provide: AuthService, useValue: auth }],
    });
  });

  const run = (guard: typeof authGuard) => TestBed.runInInjectionContext(() => guard(route, state));
  const serialize = (result: unknown) => TestBed.inject(Router).serializeUrl(result as UrlTree);

  it('authGuard lets signed-in users through', () => {
    auth.isAuthenticated.mockReturnValue(true);

    expect(run(authGuard)).toBe(true);
  });

  it('authGuard sends guests to login, remembering where they were going', () => {
    auth.isAuthenticated.mockReturnValue(false);

    expect(serialize(run(authGuard))).toBe('/login?returnUrl=%2Fflags%3Fenvironment%3DStaging');
  });

  it('guestGuard lets guests reach login/register', () => {
    auth.isAuthenticated.mockReturnValue(false);

    expect(run(guestGuard)).toBe(true);
  });

  it('guestGuard sends signed-in users to the flags page', () => {
    auth.isAuthenticated.mockReturnValue(true);

    expect(serialize(run(guestGuard))).toBe('/flags');
  });
});
