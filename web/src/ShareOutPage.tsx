import { Back } from './Back';
import { useState } from 'react';
import { ActionForm } from './ActionForm';
import { Problem, send, type Budget } from './api';
import { monthName, thisMonth } from './dates';
import { MoneyField } from './Field';
import { groupNames } from './groups';
import { Load } from './Load';
import { centsIn, formatMoney } from './money';
import { goTo } from './route';

/** Puts money in several envelopes at once, such as on pay day. */
export function ShareOutPage({ month }: { month: string }) {
  return (
    <main>
      <title>Share out money · Budget Ledger</title>
      <Back orElse={`budget/${month}`} />
      <h1>Share out money for {monthName(month)}</h1>
      <Load<Budget> path={`budget/${month}`}>
        {(budget) => <ShareOut key={month} month={month} budget={budget} />}
      </Load>
    </main>
  );
}

function ShareOut({ month, budget }: { month: string; budget: Budget }) {
  const [amounts, setAmounts] = useState<Record<string, string>>({});
  const envelopes = budget.envelopes.filter((each) => !each.isArchived);
  const left = envelopes.reduce(
    (total, { id }) => total - Math.max(centsIn(amounts[id] ?? '') ?? 0, 0),
    budget.canAssign,
  );

  return (
    <>
      <p
        role="status"
        className={left < 0 ? 'hero short sticky' : 'hero sticky'}
      >
        <strong>{formatMoney(left)}</strong>
        <span>{left < 0 ? 'more than you have' : 'left to share out'}</span>
      </p>
      <ActionForm
        button="Put it in"
        action={async () => {
          const filled = envelopes.flatMap(({ id, name }) => {
            const text = amounts[id]?.trim();

            if (!text) {
              return [];
            }

            const amount = centsIn(text);

            if (amount === null || amount <= 0) {
              throw new Problem(`${name}: enter an amount such as 12.50.`);
            }

            return { envelopeId: id, amount };
          });

          if (filled.length === 0) {
            throw new Problem('Type an amount for at least one envelope.');
          }

          await send(`budget/${month}/assign-many`, { envelopes: filled });
          goTo(`budget/${month}`);
        }}
      >
        {groupNames(envelopes).map((group, _, all) => (
          <fieldset key={group} className="group">
            {(group || all.length > 1) && <legend>{group || 'Other'}</legend>}
            {envelopes
              .filter((each) => each.group === group)
              .map(({ id, name, left: holds, needs }) => (
                <MoneyField
                  key={id}
                  label={`${name}, has ${formatMoney(holds)}${needs > 0 && month >= thisMonth() ? `, needs ${formatMoney(needs)}` : ''}`}
                  required={false}
                  value={amounts[id] ?? ''}
                  onChange={(event) => {
                    setAmounts({ ...amounts, [id]: event.target.value });
                  }}
                />
              ))}
          </fieldset>
        ))}
      </ActionForm>
    </>
  );
}
