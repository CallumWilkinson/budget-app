import {
  add,
  lastLine,
  readAll,
  replaceAll,
  withSavedEvents,
} from './browserStorage';

/**
 * Stands in for the server in the browser edition. The same C# that the server runs answers here instead, and what
 * it saves stays in this browser. Nothing is sent anywhere.
 */
interface Engine {
  /** Returns why the lines can’t be read, or null when they were. */
  Open: (saved: string[]) => string | null;
  Answer: (method: string, address: string, json: string) => Promise<string>;
}

interface Answer {
  status: number;
  type: string;
  body: string;
  saved: string[];
}

interface DotNet {
  dotnet: {
    create: () => Promise<{
      getConfig: () => { mainAssemblyName: string };
      getAssemblyExports: (
        assembly: string,
      ) => Promise<{ BudgetLedger: { Browser: { Engine: Engine } } }>;
    }>;
  };
}

/** A backup or a saved budget that this app didn’t write, or that is damaged. */
export class Unreadable extends Error {}

let starting: Promise<Engine> | undefined;
/** The newest saved line that the engine knows about, or undefined when it has to read them all again. */
let known: string | null | undefined;

/** Does what the server would, and answers the same. */
export async function answer(
  address: string,
  { method = 'GET', body }: RequestInit = {},
): Promise<Response> {
  const engine = await start();

  return withSavedEvents(async (database) => {
    await catchUp(engine, database);
    const given = await ask(engine, database, method, address, body);

    if (given.saved.length > 0) {
      keepForGood();
    }

    return new Response(given.body, {
      status: given.status,
      headers: { 'Content-Type': given.type },
    });
  });
}

/** Everything that was ever saved, as the text of a backup file. */
export function backUp(): Promise<string> {
  return withSavedEvents(async (database) => {
    const lines = await readAll(database);

    return [heading(lines), ...lines].join('\n');
  });
}

/** Puts a backup in place of everything in this browser. A file that can't be read changes nothing. */
export async function restore(backup: string): Promise<void> {
  const [first, ...lines] = backup.trim().split(/\r?\n/);

  if (first !== heading(lines)) {
    throw new Unreadable(
      'That isn’t a copy of a budget, or part of it is missing.',
    );
  }

  await replaceWith(lines);
  keepForGood();
}

/** Deletes everything, so that the next answer starts with example money again. */
export function deleteAll(): Promise<void> {
  return replaceWith([]);
}

/** The first line of a backup. It says how many follow, so that a file that was cut off is noticed. */
function heading(lines: string[]): string {
  return `Budget Ledger backup, ${String(lines.length)} lines`;
}

async function replaceWith(lines: string[]): Promise<void> {
  const engine = await start();

  await withSavedEvents(async (database) => {
    known = undefined;
    open(engine, lines);
    await replaceAll(database, lines);
  });
}

/** Asks the browser not to delete the budget when the disk gets full. */
function keepForGood(): void {
  void navigator.storage.persist();
}

function start(): Promise<Engine> {
  starting ??= load().catch((error: unknown) => {
    starting = undefined;
    throw error;
  });

  return starting;
}

async function load(): Promise<Engine> {
  const address = new URL('_framework/dotnet.js', document.baseURI).href;
  const { dotnet } = (await import(/* @vite-ignore */ address)) as DotNet;
  const { getAssemblyExports, getConfig } = await dotnet.create();
  const exports = await getAssemblyExports(getConfig().mainAssemblyName);

  return exports.BudgetLedger.Browser.Engine;
}

function open(engine: Engine, lines: string[]): void {
  const reason = engine.Open(lines);

  if (reason !== null) {
    throw new Unreadable(reason);
  }
}

/** Tells the engine what another tab saved since. The first time ever, it starts with example money. */
async function catchUp(engine: Engine, database: IDBDatabase): Promise<void> {
  const newest = await lastLine(database);

  if (newest === known && newest !== null) {
    return;
  }

  open(engine, await readAll(database));
  known = newest;

  if (newest === null) {
    await ask(engine, database, 'POST', 'examples');
  }
}

async function ask(
  engine: Engine,
  database: IDBDatabase,
  method: string,
  address: string,
  body?: BodyInit | null,
): Promise<Answer> {
  const json = typeof body === 'string' ? body : '';
  const given = JSON.parse(
    await engine.Answer(method, address, json),
  ) as Answer;

  if (given.saved.length > 0) {
    // If saving fails, the engine is ahead of what is saved, so it has to start again.
    known = undefined;
    await add(database, given.saved);
    known = await lastLine(database);
  }

  return given;
}
