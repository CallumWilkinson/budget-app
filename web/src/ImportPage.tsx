import { useState } from 'react';
import { ActionForm } from './ActionForm';
import {
  ask,
  Problem,
  send,
  type Account,
  type BankRow,
  type Budget,
} from './api';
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
  BeforeOpening: ' · From before this account was opened',
  BeforeCorrection: ' · May be part of when you matched the bank',
};

export function ImportPage({ accountId }: { accountId: string }) {
  const [file, setFile] = useState<File>();
  const [rows, setRows] = useState<BankRow[]>();

  return (
    <main>
      <title>Import · Budget Ledger</title>
      <a href={`#/account/${accountId}`}>‹ Account</a>
      <h1>Import from your bank</h1>
      {rows ? (
        <Load<Account[]> path="accounts">
          {(accounts) => (
            <Load<Budget> path={`budget/${thisMonth()}`}>
              {(budget) => (
                <ChooseRows
                  accountId={accountId}
                  rows={rows}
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

              setRows(
                await ask<BankRow[]>(`accounts/${accountId}/import/preview`, {
                  csv: await file.text(),
                  moneyOutIsPlus: read('money-out') === 'plus',
                }),
              );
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
  budget,
  others,
}: {
  accountId: string;
  rows: BankRow[];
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
            .map((row) => ({ ...row, ...destination(read(row.id)) }))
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
                <select name={row.id} required defaultValue={firstChoice(row)}>
                  <option value="" disabled>
                    {row.similarOn
                      ? 'Is it the same one?'
                      : 'Choose an envelope'}
                  </option>
                  <option value="leave-out">
                    {row.similarOn ? 'Yes, leave it out' : 'Leave out'}
                  </option>
                  {row.amount > 0 && <option value="income">Income</option>}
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

/** What is probably right, so that most lines need no tap. */
function firstChoice({
  status,
  amount,
  envelopeId,
  similarOn,
}: BankRow): string {
  if (status !== 'New') {
    return 'leave-out';
  }

  // Only the household can tell whether it is the same thing.
  if (similarOn) {
    return '';
  }

  if (amount > 0) {
    return 'income';
  }

  return envelopeId ? `envelope ${envelopeId}` : '';
}

function destination(choice: string) {
  const [kind, id = null] = choice.split(' ');

  return {
    isLeftOut: kind === 'leave-out',
    envelopeId: kind === 'envelope' ? id : null,
    otherAccountId: kind === 'account' ? id : null,
  };
}
