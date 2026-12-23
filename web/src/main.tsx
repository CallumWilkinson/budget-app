import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import { Problem } from './api';
import { App } from './App';
import './index.css';

const root = document.getElementById('root');

if (!root) {
  throw new Error('Missing #root element');
}

const queries = new QueryClient({
  defaultOptions: {
    queries: {
      networkMode: 'always',
      // An answer won't change by asking again, but a lost connection may come back.
      retry: (failures, error) =>
        failures < 2 && error instanceof Problem && error.status === 0,
    },
    // When offline, say so instead of saving silently later.
    mutations: { networkMode: 'always' },
  },
});

createRoot(root).render(
  <StrictMode>
    <QueryClientProvider client={queries}>
      <App />
    </QueryClientProvider>
  </StrictMode>,
);
