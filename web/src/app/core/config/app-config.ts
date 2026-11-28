import { InjectionToken } from '@angular/core';

/**
 * Runtime configuration, read from `config.json` before bootstrap (see `src/main.ts`), so one
 * build can be deployed to every environment.
 */
export interface AppConfig {
  /** Origin of the REST API; requests go to `${apiUrl}/api/...`. Empty = same origin. */
  apiUrl: string;
}

export const APP_CONFIG = new InjectionToken<AppConfig>('APP_CONFIG');

function isAppConfig(value: unknown): value is AppConfig {
  if (typeof value !== 'object' || value === null) {
    return false;
  }
  return typeof (value as { apiUrl?: unknown }).apiUrl === 'string';
}

/**
 * Fetches and validates `config.json` (served from `public/`, relative to the base href).
 * `fetchFn` is a parameter so specs can pass a fake.
 */
export async function loadAppConfig(
  fetchFn: typeof fetch = fetch,
  url = 'config.json',
): Promise<AppConfig> {
  // no-cache: a new deploy's config is picked up at once.
  const response = await fetchFn(url, { cache: 'no-cache' });
  if (!response.ok) {
    throw new Error(`Could not load ${url}: HTTP ${String(response.status)}`);
  }
  const config: unknown = await response.json();
  if (!isAppConfig(config)) {
    throw new Error(`${url} must contain a string "apiUrl" field`);
  }
  // Only the known fields, so extra keys in the file don't leak into the app.
  return { apiUrl: config.apiUrl };
}
