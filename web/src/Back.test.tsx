import { screen } from '@testing-library/react';

/** Opens the app at an address as if in a new browser tab, where nobody came from another page. */
async function openDirectly(path: string) {
  window.location.hash = `#/${path}`;
  vi.resetModules();
  const { open, serve } = await import('./test-setup');
  serve({});
  open(path);
}

describe('the back link of a page that was opened directly', () => {
  const pages = [
    { page: 'envelope/e1/2026-11', to: '#/budget/2026-11' },
    { page: 'share-out/2026-11', to: '#/budget/2026-11' },
    { page: 'account/a1', to: '#/accounts' },
    { page: 'import/a1', to: '#/check-file' },
    { page: 'bank-file', to: '#/spending' },
    { page: 'fix/2026-12/s1', to: '#/activity' },
    { page: 'bills', to: '#/more' },
    { page: 'built', to: '#/home' },
  ];

  for (const { page, to } of pages) {
    it(`Given the page ${page}, When it is opened directly, Then the way back is ${to}`, async () => {
      // Given
      const address = page;

      // When
      await openDirectly(address);

      // Then
      expect(await screen.findByText('‹ Back')).toHaveAttribute('href', to);
    });
  }
});
