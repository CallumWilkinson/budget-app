import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { render, screen } from '@testing-library/react';
import { App } from './App';

function renderApp() {
  const client = new QueryClient({
    defaultOptions: { queries: { retry: false } },
  });

  render(
    <QueryClientProvider client={client}>
      <App />
    </QueryClientProvider>,
  );
}

describe('App', () => {
  afterEach(() => {
    vi.unstubAllGlobals();
  });

  it('Given the API is up, When the page loads, Then it shows the app name and currency', async () => {
    // Given
    vi.stubGlobal(
      'fetch',
      vi.fn(() =>
        Promise.resolve(
          Response.json({ name: 'budget-ledger', currency: 'AUD' }),
        ),
      ),
    );

    // When
    renderApp();

    // Then
    expect(
      await screen.findByText(/budgeting in/i, { selector: 'p' }),
    ).toHaveTextContent('Connected to budget-ledger. Budgeting in AUD.');
  });

  it('Given the API is down, When the page loads, Then it says the server is unreachable', async () => {
    // Given
    vi.stubGlobal(
      'fetch',
      vi.fn(() => Promise.resolve(new Response(null, { status: 503 }))),
    );

    // When
    renderApp();

    // Then
    expect(
      await screen.findByText('Can’t reach the server.'),
    ).toBeInTheDocument();
  });

  it('Given the API has not answered yet, When the page loads, Then it shows it is connecting', () => {
    // Given
    vi.stubGlobal(
      'fetch',
      vi.fn(() => new Promise<Response>(() => undefined)),
    );

    // When
    renderApp();

    // Then
    expect(screen.getByText('Connecting…')).toBeInTheDocument();
  });

  it('Given the API is up, When the page has loaded, Then it no longer says it is connecting', async () => {
    // Given
    vi.stubGlobal(
      'fetch',
      vi.fn(() =>
        Promise.resolve(
          Response.json({ name: 'budget-ledger', currency: 'AUD' }),
        ),
      ),
    );

    // When
    renderApp();
    await screen.findByText(/budgeting in/i);

    // Then
    expect(screen.queryByText('Connecting…')).not.toBeInTheDocument();
  });

  it('Given the API is up, When the page has loaded, Then it shows no error', async () => {
    // Given
    vi.stubGlobal(
      'fetch',
      vi.fn(() =>
        Promise.resolve(
          Response.json({ name: 'budget-ledger', currency: 'AUD' }),
        ),
      ),
    );

    // When
    renderApp();
    await screen.findByText(/budgeting in/i);

    // Then
    expect(
      screen.queryByText('Can’t reach the server.'),
    ).not.toBeInTheDocument();
  });
});
