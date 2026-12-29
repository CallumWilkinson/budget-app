import { useSyncExternalStore } from 'react';
import { isBrowserEdition } from './edition';

/** The pages under each tab. Any other address shows the budget. */
const pagesOf: Record<string, string[]> = {
  spending: ['spending', 'bank-file', 'shops'],
  activity: ['activity', 'add', 'again', 'find', 'fix'],
  more: [
    ...['more', 'accounts', 'account', 'backup', 'share', 'password'],
    ...['bills', 'bill', 'ahead', 'year', 'split', 'check-file', 'import'],
    ...['history', 'changes', 'put-away', 'private', 'how', 'built'],
  ],
  // The page that welcomes new visitors comes before the tabs.
  none: ['home'],
};

export function tabOf(page = ''): string {
  const tabs = Object.keys(pagesOf);

  return tabs.find((tab) => pagesOf[tab]?.includes(page)) ?? 'budget';
}

/**
 * The addresses that led to this page, and its own at the end. A tab starts a new list. A page that is already in it,
 * such as the same one for another month, takes its old place, so that going back never goes round in circles.
 */
let trail = [addressNow()];

window.addEventListener('hashchange', () => {
  const address = addressNow();
  const page = pageOf(address);
  const before = trail.findIndex((each) => pageOf(each) === page);

  if (tabOf(page) === page) {
    trail = [];
  } else if (before >= 0) {
    trail = trail.slice(0, before);
  }

  trail.push(address);
});

/** The address that somebody came here from, or the page's tab when they opened it directly. */
export function cameFrom(): string {
  return trail.at(-2) ?? tabOf(pageOf(addressNow()));
}

function addressNow(): string {
  const first = isBrowserEdition() ? 'home' : 'budget';

  return window.location.hash.replace('#/', '') || first;
}

function pageOf(address: string): string | undefined {
  return address.split('/')[0];
}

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
  return useSyncExternalStore(subscribe, addressNow).split('/');
}

export function goTo(path: string): void {
  window.location.hash = `#/${path}`;
}
