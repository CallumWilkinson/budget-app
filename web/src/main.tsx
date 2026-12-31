import { QueryClientProvider } from '@tanstack/react-query';
import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import { App } from './App';
import { isBrowserEdition, isWindowsApp } from './edition';
import './index.css';
import { createQueries } from './queries';

const root = document.getElementById('root');

if (!root) {
  throw new Error('Missing #root element');
}

createRoot(root).render(
  <StrictMode>
    <QueryClientProvider client={createQueries()}>
      <App />
    </QueryClientProvider>
  </StrictMode>,
);

if (isBrowserEdition() && !isWindowsApp()) {
  // Keeps a copy of the app itself, so that it opens without the internet. The Windows app has its own.
  void navigator.serviceWorker.register('offline.js', {
    // The browser could otherwise remember an old list of files for a while.
    updateViaCache: 'none',
  });
}
