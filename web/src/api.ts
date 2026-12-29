import { isBrowserEdition } from './edition';
import * as localServer from './localServer';

export interface Account {
  id: string;
  name: string;
  openedOn: string;
  balance: number;
}

export interface Envelope {
  id: string;
  name: string;
  carriedOver: number;
  assigned: number;
  spent: number;
  left: number;
  canTake: number;
  /** What to put in, or 0 for no goal. */
  goal: number;
  /** The first day of the month to have the goal by the end of, or null to put it in every month. */
  goalBy: string | null;
  /** What is still missing this month. */
  needs: number;
  /** What it is shown under, or '' for no group. */
  group: string;
  note: string;
  isPinned: boolean;
  isArchived: boolean;
}

export interface Budget {
  unassigned: number;
  canAssign: number;
  /** What it takes to give each envelope with nothing yet the same as last month. */
  sameAsLastMonth: number;
  neededForGoals: number;
  /** Whether it is made-up money, which can be cleared. */
  isExample: boolean;
  /** An account that a bank file made, while nobody has said what is in it. */
  startFrom: { id: string; name: string; lastDay: string } | null;
  envelopes: Envelope[];
}

export type EntryKind =
  'Spending' | 'Income' | 'Refund' | 'Transfer' | 'Correction';

export interface Entry {
  id: string;
  kind: EntryKind;
  date: string;
  amount: number;
  description: string;
  account: string;
  toAccount: string | null;
  envelope: string | null;
  accountId: string;
  toAccountId: string | null;
  envelopeId: string | null;
}

export const frequencies = {
  Weekly: 'Every week',
  Fortnightly: 'Every two weeks',
  Monthly: 'Every month',
  Quarterly: 'Every three months',
  Yearly: 'Every year',
};

/** A regular bill, regular income, which has no envelope, or a regular transfer, which has a second account. */
export interface RegularPayment {
  name: string;
  amount: number;
  due: string;
  every: keyof typeof frequencies;
  accountId: string;
  envelopeId: string | null;
  toAccountId?: string | null;
}

export interface Bill extends RegularPayment {
  id: string;
  leftThisMonth: number;
  account: string;
  envelope: string | null;
  toAccount: string | null;
}

/** What an account's bills and pay will do to its balance, if nothing else happens. */
export interface AccountAhead {
  id: string;
  name: string;
  balance: number;
  comingUp: { date: string; name: string; change: number; balance: number }[];
}

export interface BankRow {
  id: string;
  date: string;
  amount: number;
  description: string;
  status: 'New' | 'AlreadyThere' | 'BeforeOpening' | 'BeforeCorrection';
  envelopeId: string | null;
  similarOn: string | null;
  /** The bill or regular income that it is probably for. */
  billId: string | null;
}

export interface MonthTotal {
  month: string;
  total: number;
}

/** What came in and went out in twelve months. */
export interface YearReport {
  income: number;
  spent: number;
  envelopes: {
    id: string;
    name: string;
    spent: number;
    /** In the twelve months, or the one month, before. */
    spentBefore: number;
  }[];
}

export interface SpendingReport extends YearReport {
  months: MonthTotal[];
  /** What was in all accounts at the end of each of those months. */
  balances: MonthTotal[];
}

export interface Change {
  number: number;
  savedAt: string;
  text: string;
  /** The email address of whoever did it, when that is known. */
  by: string | null;
}

export interface PutAway {
  accounts: { id: string; name: string }[];
  envelopes: { id: string; name: string }[];
}

export interface PastDay {
  accounts: Account[];
  budget: Budget;
}

/** Something the person should read, in plain English. */
export class Problem extends Error {
  readonly status: number;

  constructor(message: string, status = 0) {
    super(message);
    this.status = status;
  }
}

/** No connection, or a server in between that gave up waiting. */
const unanswered = new Set([0, 502, 504]);

/** Not a lost connection, so asking again on its own won't help. */
const deviceFailed = 500;

export async function get<T>(path: string): Promise<T> {
  const response = await request(path);

  return (await response.json()) as T;
}

export async function getFile(
  path: string,
): Promise<{ type: string; text: string }> {
  const response = await request(path);

  return {
    type: response.headers.get('Content-Type') ?? 'text/plain',
    text: await response.text(),
  };
}

/** Sends something and returns the server's answer. */
export async function ask<T>(path: string, body: object): Promise<T> {
  const response = await submit(path, body, 'POST');

  return (await response.json()) as T;
}

export async function send(
  path: string,
  body: object = {},
  method = 'POST',
): Promise<void> {
  await submit(path, body, method);
}

async function submit(
  path: string,
  body: object,
  method: string,
): Promise<Response> {
  try {
    return await request(path, {
      method,
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(body),
    });
  } catch (error) {
    // No answer doesn't mean that nothing was saved, and saving again could count it twice.
    if (error instanceof Problem && unanswered.has(error.status)) {
      throw new Problem(
        'The connection dropped, so this may already be done. Check before you try again.',
        error.status,
      );
    }

    throw error;
  }
}

async function request(path: string, init?: RequestInit): Promise<Response> {
  const response = await reach(path, init);

  if (!response.ok) {
    throw new Problem(await reasonFor(response), response.status);
  }

  return response;
}

async function reach(path: string, init?: RequestInit): Promise<Response> {
  if (isBrowserEdition()) {
    return onThisDevice(() => localServer.answer(path, init));
  }

  return fetch(`/api/${path}`, init).catch(() => {
    throw new Problem(
      'Can’t reach the server. Check your connection and try again.',
    );
  });
}

/** Every line of the budget, for a backup file. Only the browser edition can make one. */
export function backUp(): Promise<string> {
  return onThisDevice(localServer.backUp);
}

export function restore(backup: string): Promise<void> {
  return onThisDevice(() => localServer.restore(backup));
}

export function deleteAll(): Promise<void> {
  return onThisDevice(localServer.deleteAll);
}

/** Says in plain English what went wrong in the browser itself, such as a full disk. */
async function onThisDevice<T>(work: () => Promise<T>): Promise<T> {
  try {
    return await work();
  } catch (error) {
    throw new Problem(
      error instanceof localServer.Unreadable
        ? error.message
        : 'This browser couldn’t open or save your budget. Reload the page and try again.',
      deviceFailed,
    );
  }
}

async function reasonFor(response: Response): Promise<string> {
  const problem = (await response.json().catch(() => ({}))) as {
    detail?: string;
  };

  if (problem.detail) {
    return problem.detail;
  }

  return 'Something went wrong. Try again.';
}
