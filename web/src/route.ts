import { useSyncExternalStore } from 'react';

function subscribe(onChange: () => void) {
  window.addEventListener('hashchange', onChange);

  return () => {
    window.removeEventListener('hashchange', onChange);
  };
}

/** The parts of the address after #/, so #/activity/2026-12 is ['activity', '2026-12']. The home page is the budget. */
export function useRoute(): string[] {
  const hash = useSyncExternalStore(subscribe, () => window.location.hash);

  return (hash.replace('#/', '') || 'budget').split('/');
}

export function goTo(path: string): void {
  window.location.hash = `#/${path}`;
}
