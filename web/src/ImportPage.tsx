import { Back } from './Back';
import { useState } from 'react';
import { ActionForm } from './ActionForm';
import {
  ask,
  get,
  Problem,
  send,
  type Account,
  type BankRow,
  type Bill,
  type Budget,
} from './api';
import { kindOf } from './bills';
import { Choice } from './Choice';
import { dayName, thisMonth } from './dates';
import { Field } from './Field';
import { Load } from './Load';
import { formatMoney } from './money';
import { goTo } from './route';

const largestFile = 1_000_000;

const warnings = {
  New: '',
  AlreadyThere: ' · Looks like it’s already there',
  BeforeOpening: ' · From before the account was opened',
  BeforeCorrection: ' · May be part of when you matched the bank',
};

/** For somebody who comes from the list of everything the app does, and not from an account. */
export function ChooseAccount() {
  return (
    <main>
      <title>Check a bank file · Budget Ledger</title>
      <Back />
      <h1>Which account is the file from?</h1>
      <Load<Account[]> path="accounts">
        {(accounts) =>
          accounts.length === 0 ? (
            <a className="button" href="#/accounts">
              Add an account first
            </a>
          ) : (
            <ul className="rows">
              {accounts.map(({ id, name }) => (
                <li key={id}>
                  <a className="row" href={`#/import/${id}`}>
                    {name}
                  </a>
                </li>
              ))}
            </ul>
          )
        }
      </Load>
    </main>
  );
}

export function ImportPage({ accountId }: { accountId: string }) {
  const [file, setFile] = useState<File>();
  const [found, setFound] = useState<{ rows: BankRow[]; bills: Bill[] }>();

  return (
    <main>
      <title>Import · Budget Ledger</title>
      <Back orElse={`account/${accountId}`} />
      <h1>Import from your bank</h1>
      {found ? (
        <Load<Account[]> path="accounts">
          {(accounts) => (
            <Load<Budget> path={`budget/${thisMonth()}`}>
              {(budget) => (
                <ChooseRows
                  accountId={accountId}
                  rows={found.rows}
                  bills={found.bills.filter(
                    ({ accountId: from, toAccountId: to }) =>
                      [from, to].includes(accountId),
                  )}
                  budget={budget}
                  others={accounts.filter((each) => each.id !== accountId)}
                />
              )}
            </Load>
          )}
        </Load>
      ) : (
        <section className="card">
          <p>
            In your bank’s app or website, download this account’s transactions
            as a CSV file, then choose it here. Nothing is saved until you have
            checked it.
          </p>
          <ActionForm
            button="Read the file"
            action={async (read) => {
              if (!file) {
                throw new Problem('Choose a file first.');
              }

              if (file.size > largestFile) {
                throw new Problem(
                  'That file is too big. Download a shorter period from your bank.',
                );
              }

              setFound({
                // Kept as they were, so that a bill that somebody else pays meanwhile isn’t paid twice.
                bills: await get<Bill[]>('bills'),
                rows: await ask<BankRow[]>(
                  `accounts/${accountId}/import/preview`,
                  {
                    csv: await file.text(),
                    moneyOutIsPlus: read('money-out') === 'plus',
                  },
                ),
              });
            }}
          >
            <Field
              label="CSV file"
              type="file"
              accept=".csv,text/csv"
              required={false}
              onChange={(event) => {
                setFile(event.target.files?.[0]);
              }}
            />
            <Choice
              label="How this file shows money out"
              name="money-out"
              options={[
                { id: 'minus', name: 'With a minus, or in its own column' },
                { id: 'plus', name: 'Without a minus, like some cards' },
              ]}
            />
          </ActionForm>
        </section>
      )}
    </main>
  );
}

function ChooseRows({
  accountId,
  rows,
  bills,
  budget,
  others,
}: {
  accountId: string;
  rows: BankRow[];
  bills: Bill[];
  budget: Budget;
  others: Account[];
}) {
  return (
    <>
      <p>
        Say what each line was for, then import them all at once. Money out
        should have a minus here. If it doesn’t, read the file again and choose
        the other way that it shows money out.
      </p>
      <ActionForm
        button="Import"
        action={async (read) => {
          const chosen = rows
            .map((row) => ({ ...row, ...destination(read(row.id), bills) }))
            .filter((row) => !row.isLeftOut);

          if (chosen.length === 0) {
            throw new Problem('Every line is left out, so nothing was saved.');
          }

          await send(`accounts/${accountId}/import`, { rows: chosen });
          goTo('activity');
        }}
      >
        <ul className="rows">
          {rows.map((row) => (
            <li key={row.id} className="bank-row">
              <label>
                <span>{row.description}</span>
                <strong>{formatMoney(row.amount)}</strong>
                <small>
                  {dayName(row.date)}
                  {warnings[row.status]}
                  {row.similarOn &&
                    ` · Could be the one you have from ${dayName(row.similarOn)}`}
                </small>
                <select
                  name={row.id}
                  required
                  defaultValue={firstChoice(row, bills)}
                >
                  <option value="" disabled>
                    {row.similarOn
                      ? 'Is it the same one?'
                      : 'Choose an envelope'}
                  </option>
                  <option value="leave-out">
                    {row.similarOn ? 'Yes, leave it out' : 'Leave out'}
                  </option>
                  {row.amount > 0 && <option value="income">Income</option>}
                  <BillChoices
                    comesIn={row.amount > 0}
                    bills={bills.filter(
                      (bill) => comesInto(accountId, bill) === row.amount > 0,
                    )}
                  />
                  <optgroup label={row.amount > 0 ? 'Refund to' : 'Spent from'}>
                    {budget.envelopes
                      .filter((each) => !each.isArchived)
                      .map((envelope) => (
                        <option
                          key={envelope.id}
                          value={`envelope ${envelope.id}`}
                        >
                          {envelope.name}
                        </option>
                      ))}
                  </optgroup>
                  <optgroup
                    label={row.amount > 0 ? 'Transfer from' : 'Transfer to'}
                  >
                    {others.map((account) => (
                      <option key={account.id} value={`account ${account.id}`}>
                        {account.name}
                      </option>
                    ))}
                  </optgroup>
                </select>
              </label>
            </li>
          ))}
        </ul>
      </ActionForm>
    </>
  );
}

function comesInto(accountId: string, bill: Bill): boolean {
  return kindOf(bill) === 'Income' || bill.toAccountId === accountId;
}

const kindNames = {
  Bill: 'bill',
  Income: 'regular income',
  Transfer: 'regular transfer',
};

function BillChoices({ comesIn, bills }: { comesIn: boolean; bills: Bill[] }) {
  return (
    bills.length > 0 && (
      <optgroup label={comesIn ? 'Comes in regularly' : 'Goes out regularly'}>
        {bills.map((bill) => (
          <option key={bill.id} value={`bill ${bill.id}`}>
            {bill.name} ({kindNames[kindOf(bill)]})
          </option>
        ))}
      </optgroup>
    )
  );
}

/** What is probably right, so that most lines need no tap. */
function firstChoice(
  { status, amount, envelopeId, similarOn, billId }: BankRow,
  bills: Bill[],
): string {
  if (status !== 'New') {
    return 'leave-out';
  }

  // Only the household can tell whether it is the same thing.
  if (similarOn) {
    return '';
  }

  if (bills.some((bill) => bill.id === billId)) {
    return `bill ${String(billId)}`;
  }

  if (amount > 0) {
    return 'income';
  }

  return envelopeId ? `envelope ${envelopeId}` : '';
}

function destination(choice: string, bills: Bill[]) {
  const [kind, id = null] = choice.split(' ');
  const bill = bills.find((each) => each.id === id);

  return {
    isLeftOut: kind === 'leave-out',
    envelopeId: kind === 'envelope' ? id : null,
    otherAccountId: kind === 'account' ? id : null,
    bill: bill && { id, due: bill.due },
  };
}
