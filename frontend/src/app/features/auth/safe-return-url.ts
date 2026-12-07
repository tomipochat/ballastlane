const DEFAULT_URL = '/flags';

/**
 * Only follow app-relative return URLs. Anything else ("https://evil.example", "//evil.example")
 * would turn the login page into an open redirect.
 */
export function safeReturnUrl(url: string | null | undefined): string {
  if (!url || !url.startsWith('/') || url.startsWith('//') || url.startsWith('/\\') || url.startsWith('/login')) {
    return DEFAULT_URL;
  }
  return url;
}
