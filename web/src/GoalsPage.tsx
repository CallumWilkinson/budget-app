import { Back } from './Back';
import type { Budget, Envelope } from './api';
import { monthName, thisMonth } from './dates';
import { Load } from './Load';
import { formatMoney } from './money';

/** Every goal and how far along it is, with the one to reach first at the top and those for every month last. */
export function GoalsPage() {
  return (
    <main>
      <title>Goals · Budget Ledger</title>
      <Back />
      <h1>Goals</h1>
      <Load<Budget> path={`budget/${thisMonth()}`}>
        {({ envelopes }) => {
          const goals = envelopes.filter(
            ({ goal, isArchived }) => goal > 0 && !isArchived,
          );

          return goals.length === 0 ? (
            <p>
              No envelope has a goal yet. Open one from your budget to set how
              much it should get every month, or have by a certain month.
            </p>
          ) : (
            <ul className="rows">
              {goals
                .toSorted((a, b) =>
                  (a.goalBy ?? '9999').localeCompare(b.goalBy ?? '9999'),
                )
                .map((envelope) => (
                  <li key={envelope.id}>
                    <Goal envelope={envelope} />
                  </li>
                ))}
            </ul>
          );
        }}
      </Load>
    </main>
  );
}

function Goal({
  envelope: { id, name, goal, goalBy, assigned, left, needs },
}: {
  envelope: Envelope;
}) {
  const has = Math.max(goalBy ? left : assigned, 0);

  return (
    <a className="row" href={`#/envelope/${id}/${thisMonth()}`}>
      <span>{name}</span>
      <strong>{Math.min(Math.floor((has * 100) / goal), 100)}%</strong>
      <progress aria-hidden="true" max={goal} value={has} />
      <small>
        {formatMoney(has)} of {formatMoney(goal)}{' '}
        {goalBy ? `by ${monthName(goalBy.slice(0, 7))}` : 'this month'}
      </small>
      {needs > 0 && <small>{formatMoney(needs)} to go this month</small>}
    </a>
  );
}
