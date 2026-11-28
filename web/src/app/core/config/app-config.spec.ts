import { loadAppConfig } from './app-config';

function fakeFetch(body: unknown, status = 200): typeof fetch {
  return vi.fn(() => Promise.resolve(new Response(JSON.stringify(body), { status })));
}

describe('loadAppConfig', () => {
  it('returns the apiUrl from config.json, fetched without cache', async () => {
    const fetchFn = fakeFetch({ apiUrl: 'https://api.test' });

    await expect(loadAppConfig(fetchFn)).resolves.toEqual({ apiUrl: 'https://api.test' });
    expect(fetchFn).toHaveBeenCalledWith('config.json', { cache: 'no-cache' });
  });

  it('accepts an empty apiUrl (same origin)', async () => {
    await expect(loadAppConfig(fakeFetch({ apiUrl: '' }))).resolves.toEqual({ apiUrl: '' });
  });

  it('drops unknown fields', async () => {
    await expect(loadAppConfig(fakeFetch({ apiUrl: '', extra: 1 }))).resolves.toEqual({
      apiUrl: '',
    });
  });

  it('rejects a config without a string apiUrl', async () => {
    await expect(loadAppConfig(fakeFetch({}))).rejects.toThrow(/apiUrl/);
    await expect(loadAppConfig(fakeFetch({ apiUrl: 42 }))).rejects.toThrow(/apiUrl/);
  });

  it('rejects when the file cannot be loaded', async () => {
    await expect(loadAppConfig(fakeFetch({}, 404))).rejects.toThrow(/HTTP 404/);
  });
});
