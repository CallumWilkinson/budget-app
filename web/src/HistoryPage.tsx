import { Back } from './Back';
import { ActionForm } from './ActionForm';
import type { PastDay } from './api';
import { dayName, today } from './dates';
import { Field } from './Field';
import { Load } from './Load';
import { formatMoney } from './money';
import { goTo } from './route';

export function HistoryPage({ day }: { day: string }) {
  return (
    <main>
      <title>Look back · Budget Ledger</title>
      <Back />
      <h1>Look back</h1>
      <p>
        See everything as it was at the end of a day. Anything added or undone
        since then doesn’t count.
      </p>
      <ActionForm
        button="Show"
        action={(read) => {
          goTo(`history/${read('day')}`);

          return Promise.resolve();
        }}
      >
        <Field
          key={day}
          label="Day"
          name="day"
          type="date"
          max={today()}
          defaultValue={day}
        />
      </ActionForm>
      <p>
        <a href="#/changes">See everything that changed, step by step</a>
      </p>
      <Load<PastDay> path={`history/${day}`}>
        {({ accounts, budget }) => (
          <>
            <p>The end of {dayName(day)}:</p>
            {accounts.length === 0 ? (
              <p>There were no accounts yet.</p>
            ) : (
              <>
                <h2>Accounts</h2>
                <Balances
                  rows={accounts.map(({ id, name, balance }) => ({
                    id,
                    name,
                    amount: balance,
                  }))}
                />
                <h2>Envelopes</h2>
                <Balances
                  rows={[
                    ...budget.envelopes.map(({ id, name, left }) => ({
                      id,
                      name,
                      amount: left,
                    })),
                    {
                      id: 'unassigned',
                      name: 'Unassigned money',
                      amount: budget.unassigned,
                    },
                  ]}
                />
              </>
            )}
          </>
        )}
      </Load>
    </main>
  );
}

function Balances({
  rows,
}: {
  rows: { id: string; name: string; amount: number }[];
}) {
  return (
    <ul className="rows">
      {rows.map(({ id, name, amount }) => (
        <li key={id} className={amount < 0 ? 'row short' : 'row'}>
          <span>{name}</span>
          <strong>{formatMoney(amount)}</strong>
        </li>
      ))}
    </ul>
  );
}
