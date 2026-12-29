import { ActionForm } from './ActionForm';
import { BillsDue } from './BillsDue';
import { send, type Account, type Budget, type Envelope } from './api';
import { dayName, monthName, thisMonth } from './dates';
import { BalanceFields, Field } from './Field';
import { groupNames } from './groups';
import { Load } from './Load';
import { formatMoney, parseBalance } from './money';
import { MonthHeading } from './MonthHeading';
import { UsualEnvelopes } from './UsualEnvelopes';

export function BudgetPage({ month }: { month: string }) {
  return (
    <main>
      <title>{`${monthName(month)} · Budget Ledger`}</title>
      <MonthHeading page="budget" month={month} />
      <Load<Account[]> path="accounts">
        {(accounts) =>
          accounts.length === 0 ? (
            <section className="card">
              <h2>Start with a bank file</h2>
              <p>See where your money went, with nothing to set up.</p>
              <a className="button" href="#/bank-file">
                Add a bank file
              </a>
              <p>
                Or <a href="#/accounts">add an account</a> by hand, then share
                its money out here.
              </p>
              <p>
                Only looking around? Fill this budget with example money. You
                can clear it later and start your own.
              </p>
              <ActionForm
                button="Try it with example money"
                isQuiet
                action={() => send('examples')}
              />
            </section>
          ) : (
            <Load<Budget> path={`budget/${month}`}>
              {(budget) =>
                budget.startFrom ? (
                  <>
                    <Start {...budget.startFrom} />
                    <details>
                      <summary>Not now, show the budget</summary>
                      <MonthBudget month={month} budget={budget} />
                    </details>
                  </>
                ) : (
                  <MonthBudget month={month} budget={budget} />
                )
              }
            </Load>
          )
        }
      </Load>
    </main>
  );
}

/** A bank file says what was spent, but not what there is, so everything would look overspent. */
function Start({
  id,
  name,
  lastDay,
}: {
  id: string;
  name: string;
  lastDay: string;
}) {
  return (
    <section className="card">
      <h2>Start your budget</h2>
      <p>
        Your bank file shows what you spent, but not what you had. What did your
        bank say was in {name} at the end of {dayName(lastDay)}? That is the
        last day you have here.
      </p>
      <ActionForm
        button="Start my budget"
        action={(read) =>
          send(`accounts/${id}/start`, {
            balance: parseBalance(read('amount'), read('owes')),
            lastDay,
          })
        }
      >
        <BalanceFields />
      </ActionForm>
      <p className="muted">
        What you already spent is then covered, and the rest is yours to share
        out.
      </p>
    </section>
  );
}

function MonthBudget({ month, budget }: { month: string; budget: Budget }) {
  // A goal that an old month missed doesn't need money any more.
  const hasGoals = month >= thisMonth() && budget.neededForGoals > 0;
  const overspent = budget.envelopes.reduce(
    (total, { left }) => total - Math.min(left, 0),
    0,
  );
  const canCover =
    month === thisMonth() && overspent > 0 && overspent <= budget.canAssign;
  const isSame = budget.sameAsLastMonth > 0 && !hasGoals;
  // The most useful one that there is money for gets the green button, and the others are links. None is green when
  // there isn't enough for any.
  const next = canCover
    ? 'cover'
    : hasGoals && budget.neededForGoals <= budget.canAssign
      ? 'goals'
      : isSame && budget.sameAsLastMonth <= budget.canAssign
        ? 'same'
        : 'share';

  return (
    <>
      <ReadyToAssign budget={budget} />
      {canCover && (
        <ActionForm
          button={`Cover ${formatMoney(overspent)} of overspending`}
          action={() => send(`budget/${month}/cover-overspending`)}
        />
      )}
      {hasGoals && (
        <ActionForm
          button={`Assign ${formatMoney(budget.neededForGoals)} for every goal`}
          isQuiet={next !== 'goals'}
          action={() => send(`budget/${month}/goals`)}
        />
      )}
      {isSame && (
        <ActionForm
          button={`Assign ${formatMoney(budget.sameAsLastMonth)}, the same as last month`}
          isQuiet={next !== 'same'}
          action={() => send(`budget/${month}/same-as-last-month`)}
        />
      )}
      {budget.canAssign > 0 && budget.envelopes.length > 1 && (
        <a
          className={next === 'share' ? 'button' : 'button link'}
          href={`#/share-out/${month}`}
        >
          Share it out
        </a>
      )}
      {month === thisMonth() && <BillsDue envelopes={budget.envelopes} />}
      {budget.envelopes.length === 0 && (
        <>
          <p>
            An envelope is what some of your money is for, such as groceries or
            rent.
          </p>
          <UsualEnvelopes />
        </>
      )}
      {groupNames(budget.envelopes).map((group, _, all) => {
        const envelopes = budget.envelopes.filter(
          (each) => each.group === group,
        );

        return (
          <section key={group} className="group">
            {(group || all.length > 1) && (
              <GroupHeading name={group} envelopes={envelopes} />
            )}
            <ul className="rows">
              {envelopes.map((envelope) => (
                <li key={envelope.id}>
                  <EnvelopeRow
                    month={month}
                    envelope={envelope}
                    needs={hasGoals ? envelope.needs : 0}
                  />
                </li>
              ))}
            </ul>
          </section>
        );
      })}
      <details>
        <summary>New envelope</summary>
        <ActionForm
          button="Create envelope"
          action={(read) => send('envelopes', { name: read('name') })}
        >
          <Field label="Name" name="name" maxLength={100} autoComplete="off" />
        </ActionForm>
      </details>
      {budget.isExample && (
        <details>
          <summary>This is example money</summary>
          <p>
            Clear it to start your own budget. That removes everything in this
            budget, including what you added, for everybody who shares it.{' '}
            <a href="#/bank-file">Adding your own bank file</a> clears it too.
          </p>
          <ActionForm
            button="Clear it and start my own"
            action={() => send('examples/clear')}
          />
        </details>
      )}
      <a href="#/goals">Goals</a>
    </>
  );
}

function ReadyToAssign({ budget }: { budget: Budget }) {
  const usedLater = budget.unassigned - budget.canAssign;

  return (
    <section className={budget.canAssign < 0 ? 'hero short' : 'hero'}>
      <strong>{formatMoney(budget.canAssign)}</strong>
      <span>
        {budget.canAssign < 0
          ? 'short: more is owed or assigned than you have'
          : 'ready to assign'}
      </span>
      {usedLater > 0 && (
        <small>
          {formatMoney(usedLater)} more is set aside for later months
        </small>
      )}
    </section>
  );
}

function GroupHeading({
  name,
  envelopes,
}: {
  name: string;
  envelopes: Envelope[];
}) {
  const left = envelopes.reduce((total, each) => total + each.left, 0);

  return (
    <h2>
      <span>{name || 'Other'}</span> <span>{formatMoney(left)}</span>
    </h2>
  );
}

function EnvelopeRow({
  month,
  envelope,
  needs,
}: {
  month: string;
  envelope: Envelope;
  needs: number;
}) {
  const available = envelope.carriedOver + envelope.assigned;
  const isOverspent = envelope.left < 0;
  const notes = [
    ...(isOverspent ? ['Overspent'] : []),
    ...(needs > 0 ? [`${formatMoney(needs)} to go`] : []),
  ];

  return (
    <a
      className={isOverspent ? 'row short' : 'row'}
      href={`#/envelope/${envelope.id}/${month}`}
    >
      <span>{envelope.name}</span>
      <strong>{formatMoney(envelope.left)}</strong>
      <progress
        aria-hidden="true"
        max={Math.max(available, envelope.spent, 1)}
        value={Math.max(envelope.spent, 0)}
      />
      <small>
        {formatMoney(envelope.spent)} spent
        {available > 0 && ` of ${formatMoney(available)}`}
      </small>
      {notes.length > 0 && <small>{notes.join(' · ')}</small>}
    </a>
  );
}
