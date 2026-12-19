import { fetchAppInfo } from './api';

describe('fetchAppInfo', () => {
  afterEach(() => {
    vi.unstubAllGlobals();
  });

  it('Given the API is up, When app info is fetched, Then it calls the info endpoint', async () => {
    // Given
    const fetchMock = vi.fn(() =>
      Promise.resolve(
        Response.json({ name: 'budget-ledger', currency: 'AUD' }),
      ),
    );
    vi.stubGlobal('fetch', fetchMock);

    // When
    await fetchAppInfo();

    // Then
    expect(fetchMock).toHaveBeenCalledWith('/api/info');
  });

  it('Given the API returns an error status, When app info is fetched, Then it rejects with that status', async () => {
    // Given
    vi.stubGlobal(
      'fetch',
      vi.fn(() => Promise.resolve(new Response(null, { status: 503 }))),
    );

    // When
    const result = fetchAppInfo();

    // Then
    await expect(result).rejects.toThrow('API responded with 503');
  });
});
