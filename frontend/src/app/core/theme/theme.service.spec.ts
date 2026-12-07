import { TestBed } from '@angular/core/testing';
import { THEME_STORAGE_KEY, ThemeService } from './theme.service';

describe('ThemeService', () => {
  function create(): ThemeService {
    const service = TestBed.inject(ThemeService);
    TestBed.tick(); // flush the effect that applies the theme
    return service;
  }

  beforeEach(() => {
    localStorage.clear();
    delete document.documentElement.dataset['theme'];
  });

  it('restores the stored choice and applies it to <html>', () => {
    localStorage.setItem(THEME_STORAGE_KEY, 'dark');

    const service = create();

    expect(service.theme()).toBe('dark');
    expect(document.documentElement.dataset['theme']).toBe('dark');
  });

  it('falls back to the OS preference when nothing valid is stored', () => {
    localStorage.setItem(THEME_STORAGE_KEY, 'purple');
    const prefersDark = window.matchMedia?.('(prefers-color-scheme: dark)').matches ?? false;

    expect(create().theme()).toBe(prefersDark ? 'dark' : 'light');
  });

  it('set() switches the theme and remembers it', () => {
    const service = create();

    service.set('dark');
    TestBed.tick();
    service.set('light');
    TestBed.tick();

    expect(document.documentElement.dataset['theme']).toBe('light');
    expect(localStorage.getItem(THEME_STORAGE_KEY)).toBe('light');
  });
});
