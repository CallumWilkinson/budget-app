import '@testing-library/jest-dom/vitest';
import {
  onlineManager,
  QueryClientProvider,
  timeoutManager,
} from '@tanstack/react-query';
import {
  cleanup,
  configure,
  fireEvent,
  render,
  screen,
} from '@testing-library/react';
import { createElement } from 'react';
import type { Mock } from 'vitest';
import { App } from './App';
import * as localServer from './localServer';
import { createQueries } from './queries';

// The real one has its own tests, in localServer.test.ts and web/e2e/browser. This one asks the same stand-in for the
// server as every other test.
vi.mock('./localServer', () => ({
  Unreadable: class extends Error {},
  answer: (path: string, init?: RequestInit) => fetch(`/api/${path}`, init),
  backUp: vi.fn(),
  restore: vi.fn(),
  deleteAll: vi.fn(),
}));

configure({
  getElementError: (message) => new Error(message ?? 'Not found.'),
});

// The app waits a moment before it asks a lost server again. Tests don't need to.
timeoutManager.setTimeoutProvider({
  setTimeout: (callback, delay) => setTimeout(callback, delay / 100),
  clearTimeout,
  setInterval,
  clearInterval,
});

interface Sent {
  method: string;
  path: string;
  body: unknown;
}

beforeEach(() => {
  // A slow machine can take more than half a second to draw the first screen. Mutation testing makes tests fail
  // hundreds of times, so there failing has to be quick. Its first run has no mutant yet, and every test has to pass.
  const hasMutant = (globalThis as { __stryker__?: { activeMutant?: string } })
    .__stryker__?.activeMutant;
  configure({ asyncUtilTimeout: hasMutant ? 500 : 3000 });

  // 11 AM on 24 December in Melbourne, when it is still 23 December in most of the world.
  vi.useFakeTimers({
    toFake: ['Date'],
    now: new Date('2026-12-24T00:00:00Z'),
  });
  window.location.hash = '';
  onlineManager.setOnline(true);
  vi.stubGlobal('scrollTo', vi.fn());
});

afterEach(() => {
  cleanup();
  vi.unstubAllEnvs();
  vi.unstubAllGlobals();
  vi.useRealTimers();
});

/** An answer that is an error, with a reason when the server gives one. */
export function refusal(status: number, detail?: string): Response {
  return new Response(JSON.stringify({ detail }), { status });
}

/**
 * Stands in for the server. Answers are looked up by method and path, such as 'GET accounts'.
 * Returns the list of changes the app sends.
 */
export function serve(answers: Record<string, unknown>): Sent[] {
  const sent: Sent[] = [];
  const all: Record<string, unknown> = {
    'GET auth/me': { email: 'callum@example.com' },
    'GET entries/2026-12': [],
    'GET entries/2026-11': [],
    'GET bills': [],
    'GET bills/ahead': [],
    'GET bills/regular': [],
    'GET spending/2026-12/e1': [],
    ...answers,
  };

  vi.stubGlobal('fetch', (url: string, init: RequestInit = {}) => {
    const method = init.method ?? 'GET';
    const path = url.replace('/api/', '');

    if (method !== 'GET') {
      sent.push({ method, path, body: JSON.parse(init.body as string) });
    }

    const answer = all[`${method} ${path}`];

    if (answer instanceof Error) {
      return Promise.reject(answer);
    }

    if (answer instanceof Promise) {
      return answer;
    }

    return Promise.resolve(
      answer instanceof Response
        ? answer.clone()
        : Response.json(answer ?? null),
    );
  });

  return sent;
}

/** Opens the app at an address such as 'budget/2026-12'. */
export function open(path = ''): void {
  window.location.hash = path && `#/${path}`;
  const client = createQueries();

  render(createElement(QueryClientProvider, { client }, createElement(App)));
}

/** Opens the edition without a server, where backups are kept and used by what is returned. */
export function openBrowserEdition(path = ''): {
  backUp: Mock<typeof localServer.backUp>;
  restore: Mock<typeof localServer.restore>;
  deleteAll: Mock<typeof localServer.deleteAll>;
} {
  vi.stubEnv('MODE', 'browser');
  open(path);

  return {
    backUp: vi.mocked(localServer.backUp),
    restore: vi.mocked(localServer.restore),
    deleteAll: vi.mocked(localServer.deleteAll),
  };
}

/** Whether something shows within half a second. For what must not show: it could still have been on its way. */
export async function appears(text: string | RegExp): Promise<boolean> {
  try {
    await screen.findAllByText(text, {}, { timeout: 500 });

    return true;
  } catch {
    return false;
  }
}

export async function fill(label: string, value: string): Promise<void> {
  fireEvent.change(await screen.findByLabelText(label), { target: { value } });
}

export async function press(button: string): Promise<void> {
  fireEvent.click(await screen.findByRole('button', { name: button }));
}

/** The text of every row in a list, in order. */
export async function rows(): Promise<(string | null)[]> {
  const found = await screen.findAllByRole('listitem');

  return found.map((row) => row.textContent);
}

/** Waits for the app to send its first change, then returns everything it sent. */
export async function saved(sent: Sent[]): Promise<Sent[]> {
  await vi.waitUntil(() => sent.length > 0, {
    timeout: 500,
    interval: 5,
  });

  return sent;
}
