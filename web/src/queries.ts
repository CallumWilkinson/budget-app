import { MutationCache, QueryCache, QueryClient } from '@tanstack/react-query';
import { Problem } from './api';

/** Keeps what the server said, and calls onRefused when it says that nobody is signed in. */
export function createQueries(onRefused?: () => void): QueryClient {
  const onError = (error: Error) => {
    if (error instanceof Problem && error.status === 401) {
      onRefused?.();
    }
  };

  return new QueryClient({
    queryCache: new QueryCache({ onError }),
    mutationCache: new MutationCache({ onError }),
    defaultOptions: {
      queries: {
        networkMode: 'always',
        refetchOnReconnect: true,
        // An answer won't change by asking again, but a lost connection may come back.
        retry: (failures, error) =>
          failures < 2 && error instanceof Problem && error.status === 0,
        retryDelay: 300,
      },
      // When offline, say so instead of saving silently later.
      mutations: { networkMode: 'always' },
    },
  });
}
