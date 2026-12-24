import { ActionForm } from './ActionForm';
import { send, type Budget, type Envelope, type MonthSpending } from './api';
import { Choice } from './Choice';
import { monthName } from './dates';
import { MonthEntries } from './EntryList';
import { Field, MoneyField } from './Field';
import { Load } from './Load';
import { formatMoney, parseCents } from './money';
import { MonthBars } from './MonthBars';
import { goTo } from './route';

interface Props {
  id: string;
  month: string;
}

const unassigned = { id: 'unassigned', name: 'Back to unassigned money' };

export function EnvelopePage({ id, month }: Props) {
  return (
    <main>
      <a href={`#/budget/${month}`}>‹ {monthName(month)}</a>
      <Load<Budget> path={`budget/${month}`}>
        {(budget) => {
          const envelope = budget.envelopes.find((each) => each.id === id);

          return envelope ? (
            <Details
              key={`${id} ${month}`}
              month={month}
              budget={budget}
              envelope={envelope}
            />
          ) : (
            <p>This envelope isn’t in use this month.</p>
          );
        }}
      </Load>
    </main>
  );
}

function Details({
  month,
  budget,
  envelope,
}: {
  month: string;
  budget: Budget;
  envelope: Envelope;
}) {
  const others = budget.envelopes.filter(
    (each) => each.id !== envelope.id && !each.isArchived,
  );
  const groups = new Set(budget.envelopes.map((each) => each.group));
  groups.delete('');

  return (
    <>
      <title>{`${envelope.name} · Budget Ledger`}</title>
      <h1>{envelope.name}</h1>
      <dl className="card">
        <dt>From last month</dt>
        <dd>{formatMoney(envelope.carriedOver)}</dd>
        <dt>Assigned</dt>
        <dd>{formatMoney(envelope.assigned)}</dd>
        <dt>Spent</dt>
        <dd>{formatMoney(envelope.spent)}</dd>
        <dt>Left</dt>
        <dd>{formatMoney(envelope.left)}</dd>
      </dl>
      {envelope.isArchived ? (
        <p>This envelope is archived.</p>
      ) : (
        <>
          <section className="card">
            <h2>Put money in</h2>
            <p className="muted">
              {formatMoney(budget.canAssign)} ready to assign
            </p>
            <ActionForm
              button="Assign"
              action={(read) =>
                send(`budget/${month}/assign`, {
                  envelopeId: envelope.id,
                  amount: parseCents(read('amount')),
                })
              }
            >
              <MoneyField label="Amount to put in" />
            </ActionForm>
          </section>
          <section className="card">
            <h2>Take money out</h2>
            <p className="muted">
              {formatMoney(Math.max(envelope.canTake, 0))} can be moved
            </p>
            <ActionForm
              button="Move"
              action={(read) => {
                const amount = parseCents(read('amount'));
                const to = read('to');

                return to === unassigned.id
                  ? send(`budget/${month}/take-back`, {
                      envelopeId: envelope.id,
                      amount,
                    })
                  : send(`budget/${month}/move`, {
                      fromEnvelopeId: envelope.id,
                      toEnvelopeId: to,
                      amount,
                    });
              }}
            >
              <MoneyField label="Amount to take out" />
              <Choice label="To" name="to" options={[unassigned, ...others]} />
            </ActionForm>
          </section>
          <details>
            <summary>
              {envelope.goal > 0
                ? `Goal: ${formatMoney(envelope.goal)} every month`
                : 'Set a monthly goal'}
            </summary>
            <ActionForm
              button="Save goal"
              action={(read) =>
                send(
                  `envelopes/${envelope.id}/goal`,
                  { goal: parseCents(read('amount')) },
                  'PUT',
                )
              }
            >
              <MoneyField
                key={envelope.goal}
                label="Put in every month, or 0 for no goal"
                defaultValue={
                  envelope.goal > 0 ? (envelope.goal / 100).toFixed(2) : ''
                }
              />
            </ActionForm>
          </details>
          <details>
            <summary>Rename, group or archive</summary>
            <ActionForm
              button="Rename"
              action={(read) =>
                send(
                  `envelopes/${envelope.id}/name`,
                  { name: read('name') },
                  'PUT',
                )
              }
            >
              <Field
                key={envelope.name}
                label="New name"
                name="name"
                maxLength={100}
                defaultValue={envelope.name}
              />
            </ActionForm>
            <ActionForm
              button="Save group"
              action={(read) =>
                send(
                  `envelopes/${envelope.id}/group`,
                  { name: read('group') },
                  'PUT',
                )
              }
            >
              <Field
                key={envelope.group}
                label="Group, such as Home, or blank for none"
                name="group"
                maxLength={100}
                defaultValue={envelope.group}
                required={false}
                list="groups"
                autoComplete="off"
              />
              <datalist id="groups">
                {[...groups].map((group) => (
                  <option key={group} value={group} />
                ))}
              </datalist>
            </ActionForm>
            <p>
              You can archive an envelope when it holds $0. Its history stays.
            </p>
            <ActionForm
              button="Archive"
              action={async () => {
                await send(`envelopes/${envelope.id}/archive`);
                goTo(`budget/${month}`);
              }}
            />
          </details>
        </>
      )}
      <Load<MonthSpending[]> path={`spending/${month}/${envelope.id}`}>
        {(months) =>
          months.some(({ spent }) => spent !== 0) && (
            <MonthBars page={`envelope/${envelope.id}`} months={months} />
          )
        }
      </Load>
      <h2>In {monthName(month)}</h2>
      <MonthEntries
        month={month}
        only={(entry) => entry.envelopeId === envelope.id}
      />
    </>
  );
}
