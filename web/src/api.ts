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
  isArchived: boolean;
}

export interface Budget {
  unassigned: number;
  canAssign: number;
  envelopes: Envelope[];
}

export type EntryKind = 'Spending' | 'Income' | 'Refund' | 'Transfer';

export interface Entry {
  id: string;
  kind: EntryKind;
  date: string;
  amount: number;
  description: string;
  account: string;
  toAccount: string | null;
  envelope: string | null;
}

/** Something the person should read, in plain English. */
export class Problem extends Error {
  readonly status: number;

  constructor(message: string, status = 0) {
    super(message);
    this.status = status;
  }
}

export async function get<T>(path: string): Promise<T> {
  const response = await request(path);

  return (await response.json()) as T;
}

export async function send(
  path: string,
  body: object = {},
  method = 'POST',
): Promise<void> {
  await request(path, {
    method,
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(body),
  });
}

async function request(path: string, init?: RequestInit): Promise<Response> {
  const response = await fetch(`/api/${path}`, init).catch(() => {
    throw new Problem(
      'Can’t reach the server. Check your connection and try again.',
    );
  });

  if (!response.ok) {
    throw new Problem(await reasonFor(response), response.status);
  }

  return response;
}

async function reasonFor(response: Response): Promise<string> {
  const problem = (await response.json().catch(() => ({}))) as {
    detail?: string;
  };

  if (problem.detail) {
    return problem.detail;
  }

  return response.status === 401
    ? 'You’re signed out. Reload the page to sign in again.'
    : 'Something went wrong. Try again.';
}
