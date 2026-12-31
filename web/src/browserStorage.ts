import { isWindowsApp } from './edition';
import type { SavedEvents } from './savedEvents';
import { windowsFile } from './windowsFile';

/** Keeps the budget's saved events, one line of text each, in this browser's own database. */

const events = 'events';
/** Every site at this address shares one list of names, such as all of one person's GitHub Pages. */
const name = 'budget-ledger';

/** Lets one piece of work at a time use what is saved, also between two tabs. */
export function withSavedEvents<T>(
  work: (saved: SavedEvents) => Promise<T>,
): Promise<T> {
  return navigator.locks.request(name, async () => {
    if (isWindowsApp()) {
      return work(windowsFile());
    }

    const database = await open();

    try {
      return await work({
        lastLine: () => lastLine(database),
        readAll: () => readAll(database),
        add: (lines) => add(database, lines),
        replaceAll: (lines) => replaceAll(database, lines),
      });
    } finally {
      database.close();
    }
  });
}

async function lastLine(database: IDBDatabase): Promise<string | null> {
  const cursor = await finished(
    database.transaction(events).objectStore(events).openCursor(null, 'prev'),
  );

  return (cursor?.value as string | undefined) ?? null;
}

function readAll(database: IDBDatabase): Promise<string[]> {
  return finished(
    database.transaction(events).objectStore(events).getAll(),
  ) as Promise<string[]>;
}

function add(database: IDBDatabase, lines: string[]): Promise<void> {
  return change(database, (saved) => {
    lines.forEach((line) => saved.add(line));
  });
}

function replaceAll(database: IDBDatabase, lines: string[]): Promise<void> {
  return change(database, (saved) => {
    saved.clear();
    lines.forEach((line) => saved.add(line));
  });
}

function open(): Promise<IDBDatabase> {
  const opening = indexedDB.open(name, 1);

  opening.onupgradeneeded = () => {
    opening.result.createObjectStore(events, { autoIncrement: true });
  };

  return finished(opening);
}

/** Saves everything that the work does, or none of it. */
function change(
  database: IDBDatabase,
  work: (saved: IDBObjectStore) => void,
): Promise<void> {
  return new Promise((resolve, reject) => {
    // Strict waits until the lines are on the disk, so that a flat battery can't lose them.
    const saving = database.transaction(events, 'readwrite', {
      durability: 'strict',
    });
    saving.oncomplete = () => {
      resolve();
    };
    saving.onabort = () => {
      reject(saving.error ?? new Error('Nothing was saved.'));
    };
    work(saving.objectStore(events));
  });
}

function finished<T>(request: IDBRequest<T>): Promise<T> {
  return new Promise((resolve, reject) => {
    request.onsuccess = () => {
      resolve(request.result);
    };
    request.onerror = () => {
      reject(request.error ?? new Error('The browser refused.'));
    };
  });
}
