import { Back } from './Back';
import { ActionForm } from './ActionForm';
import { send, type Budget, type Envelope, type MonthTotal } from './api';
import { Choice } from './Choice';
import { addMonths, lastDay, monthName, thisMonth, today } from './dates';
import { MonthEntries } from './EntryList';
import { Field, MoneyField } from './Field';
import { Load } from './Load';
import { formatMoney, parseCents } from './money';
import { MonthBars } from './MonthBars';
import { goTo } from './route';
import { usualSpending } from './usual';

interface Props {
  id: string;
  month: string;
}

const unassigned = { id: 'unassigned', name: 'Back to unassigned money' };

export function EnvelopePage({ id, month }: Props) {
  return (
    <main>
      <Back orElse={`budget/${month}`} />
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
            <p>This envelope isn’t in use in {monthName(month)}.</p>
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
      <p className="muted">{monthName(month)}</p>
      {envelope.note && <p>{envelope.note}</p>}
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
      {month === thisMonth() && <PerDay envelope={envelope} />}
      {envelope.goal > 0 && !envelope.isArchived && (
        <p>
          Goal: {formatMoney(envelope.goal)} {goalWhen(envelope)}
        </p>
      )}
      {envelope.isArchived ? (
        <p>This envelope is archived.</p>
      ) : (
        <>
          <section className="card">
            <h2>Put money in</h2>
            <p className="muted">
              {formatMoney(budget.canAssign)} ready to assign
            </p>
            {envelope.needs > 0 && month >= thisMonth() && (
              <p className="muted">
                {formatMoney(envelope.needs)} more is needed for this envelope’s
                goal
              </p>
            )}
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
            <summary>Goal, name, group or archive</summary>
            <Goal envelope={envelope} />
            <ActionForm
              button={
                envelope.isPinned ? 'Unpin from the top' : 'Pin to the top'
              }
              action={() =>
                send(
                  `envelopes/${envelope.id}/pin`,
                  { isPinned: !envelope.isPinned },
                  'PUT',
                )
              }
            />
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
              button="Save note"
              action={(read) =>
                send(
                  `envelopes/${envelope.id}/note`,
                  { text: read('note') },
                  'PUT',
                )
              }
            >
              <Field
                key={envelope.note}
                label="Note, such as when it is due"
                name="note"
                maxLength={200}
                defaultValue={envelope.note}
                required={false}
                autoComplete="off"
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
      <Load<MonthTotal[]> path={`spending/${month}/${envelope.id}`}>
        {(months) =>
          months.some(({ total }) => total !== 0) && (
            <>
              <MonthBars
                title="Spent each month"
                page={`envelope/${envelope.id}`}
                months={months}
              />
              <Usually before={months.slice(0, -1)} />
            </>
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

/** How far the rest goes. An envelope that nothing was spent from, such as savings, isn't used up day by day. */
function PerDay({ envelope: { spent, left } }: { envelope: Envelope }) {
  const daysLeft =
    Number(lastDay(thisMonth()).slice(-2)) - Number(today().slice(-2)) + 1;
  const perDay = Math.floor(left / daysLeft);

  return (
    spent > 0 &&
    perDay > 0 && (
      <p>That leaves {formatMoney(perDay)} a day until the end of the month.</p>
    )
  );
}

function Usually({ before }: { before: MonthTotal[] }) {
  const usual = usualSpending(before);

  return (
    usual > 0 && <p>You usually spend about {formatMoney(usual)} a month.</p>
  );
}

const everyMonth = { id: 'monthly', name: 'Put it in every month' };
const longestInMonths = 60;

function goalWhen({ goalBy }: Envelope): string {
  return goalBy
    ? `by the end of ${monthName(goalBy.slice(0, 7))}`
    : 'every month';
}

function Goal({ envelope }: { envelope: Envelope }) {
  const { goal, goalBy } = envelope;
  const months = Array.from({ length: longestInMonths }, (_, count) => {
    const month = addMonths(thisMonth(), count);

    return { id: month, name: `Have it by the end of ${monthName(month)}` };
  });
  const isGone = goalBy && !months.some((each) => goalBy.startsWith(each.id));

  return (
    <ActionForm
      button="Save goal"
      action={(read) => {
        const by = read('by');

        return send(
          `envelopes/${envelope.id}/goal`,
          {
            goal: parseCents(read('amount')),
            by: by === everyMonth.id ? null : `${by}-01`,
          },
          'PUT',
        );
      }}
    >
      <MoneyField
        key={goal}
        label="How much, or 0 for no goal"
        defaultValue={goal > 0 ? (goal / 100).toFixed(2) : ''}
      />
      <Choice
        key={goalBy}
        label="When"
        name="by"
        prompt={isGone ? 'Choose when' : undefined}
        chosen={goalBy?.slice(0, 7) ?? everyMonth.id}
        options={[everyMonth, ...months]}
      />
    </ActionForm>
  );
}
