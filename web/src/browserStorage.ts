/** Keeps the budget's saved events, one line of text each, in this browser's own database. */

const events = 'events';
/** Every site at this address shares one list of names, such as all of one person's GitHub Pages. */
const name = 'budget-ledger';

/** Lets one piece of work at a time use what is saved, also between two tabs. */
export function withSavedEvents<T>(
  work: (database: IDBDatabase) => Promise<T>,
): Promise<T> {
  return navigator.locks.request(name, async () => {
    const database = await open();

    try {
      return await work(database);
    } finally {
      database.close();
    }
  });
}

/** The newest line, or null when nothing was ever saved. */
export async function lastLine(database: IDBDatabase): Promise<string | null> {
  const cursor = await finished(
    database.transaction(events).objectStore(events).openCursor(null, 'prev'),
  );

  return (cursor?.value as string | undefined) ?? null;
}

export function readAll(database: IDBDatabase): Promise<string[]> {
  return finished(
    database.transaction(events).objectStore(events).getAll(),
  ) as Promise<string[]>;
}

export function add(database: IDBDatabase, lines: string[]): Promise<void> {
  return change(database, (saved) => {
    lines.forEach((line) => saved.add(line));
  });
}

export function replaceAll(
  database: IDBDatabase,
  lines: string[],
): Promise<void> {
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
