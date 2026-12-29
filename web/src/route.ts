import { useSyncExternalStore } from 'react';
import { isBrowserEdition } from './edition';

function subscribe(onChange: () => void) {
  window.addEventListener('hashchange', onChange);

  return () => {
    window.removeEventListener('hashchange', onChange);
  };
}

/**
 * The parts of the address after #/, so #/activity/2026-12 is ['activity', '2026-12']. The first page is the budget,
 * or in the browser edition the one that welcomes new visitors.
 */
export function useRoute(): string[] {
  const hash = useSyncExternalStore(subscribe, () => window.location.hash);

  const first = isBrowserEdition() ? 'home' : 'budget';

  return (hash.replace('#/', '') || first).split('/');
}

export function goTo(path: string): void {
  window.location.hash = `#/${path}`;
}
