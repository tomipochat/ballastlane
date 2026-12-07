import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';
import { DEMO_CREDENTIALS, LoginPage } from './login-page';

describe('LoginPage', () => {
  let fixture: ComponentFixture<LoginPage>;
  let element: HTMLElement;
  let router: Router;
  const auth = { login: vi.fn() };

  beforeEach(async () => {
    vi.clearAllMocks();
    TestBed.configureTestingModule({
      providers: [provideRouter([]), { provide: AuthService, useValue: auth }],
    });
    router = TestBed.inject(Router);
    vi.spyOn(router, 'navigateByUrl').mockResolvedValue(true);
    fixture = TestBed.createComponent(LoginPage);
    element = fixture.nativeElement;
    await fixture.whenStable();
  });

  async function fill(username: string, password: string): Promise<void> {
    for (const [name, value] of [['username', username], ['password', password]]) {
      const input = element.querySelector<HTMLInputElement>(`input[formControlName="${name}"]`)!;
      input.value = value;
      input.dispatchEvent(new Event('input'));
    }
    element.querySelector('form')!.dispatchEvent(new Event('submit'));
    await fixture.whenStable();
  }

  it('requires both fields before calling the API', async () => {
    await fill('', '');

    expect(auth.login).not.toHaveBeenCalled();
    expect(element.textContent).toContain('Username is required');
  });

  it('signs in and goes to the (safe) return url', async () => {
    auth.login.mockReturnValue(of({}));
    fixture.componentRef.setInput('returnUrl', '/flags?environment=Production');

    await fill('demo', 'Demo1234!');

    expect(auth.login).toHaveBeenCalledWith({ username: 'demo', password: 'Demo1234!' });
    expect(router.navigateByUrl).toHaveBeenCalledWith('/flags?environment=Production');
  });

  it('never redirects off-site after login', async () => {
    auth.login.mockReturnValue(of({}));
    fixture.componentRef.setInput('returnUrl', 'https://evil.example');

    await fill('demo', 'Demo1234!');

    expect(router.navigateByUrl).toHaveBeenCalledWith('/flags');
  });

  it('shows the API error message when credentials are wrong', async () => {
    auth.login.mockReturnValue(
      throwError(() => new HttpErrorResponse({ status: 401, error: { detail: 'Invalid username or password.' } })),
    );

    await fill('demo', 'wrong');

    expect(element.querySelector('[role="alert"]')?.textContent).toContain('Invalid username or password.');
  });

  it('"Use it" signs in with the seeded demo account', async () => {
    auth.login.mockReturnValue(of({}));
    const useIt = [...element.querySelectorAll('button')].find((b) => b.textContent?.includes('Use it'))!;

    useIt.click();
    await fixture.whenStable();

    expect(auth.login).toHaveBeenCalledWith(DEMO_CREDENTIALS);
  });
});
