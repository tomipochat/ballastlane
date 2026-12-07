import { safeReturnUrl } from './safe-return-url';

describe('safeReturnUrl', () => {
  it.each(['/flags', '/flags?environment=Production'])('keeps app-relative url %s', (url) => {
    expect(safeReturnUrl(url)).toBe(url);
  });

  it.each([undefined, null, '', 'https://evil.example', '//evil.example', '/\\evil.example', '/login'])(
    'falls back to /flags for %s',
    (url) => {
      expect(safeReturnUrl(url)).toBe('/flags');
    },
  );
});
