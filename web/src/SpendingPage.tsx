import { useQuery } from '@tanstack/react-query';
import { get, type Budget, type Entry, type SpendingReport } from './api';
import { addMonths, monthName, thisMonth, today } from './dates';
import { Load } from './Load';
import { formatMoney } from './money';
import { MonthBars } from './MonthBars';
import { MonthHeading } from './MonthHeading';
import { spentOn, usualSpending } from './usual';

export function SpendingPage({ month }: { month: string }) {
  return (
    <main>
      <title>{`Spending in ${monthName(month)} · Budget Ledger`}</title>
      <MonthHeading page="spending" month={month} />
      <ExampleNote />
      <Load<SpendingReport> path={`spending/${month}`}>
        {({ income, spent, months, balances, envelopes }) => (
          <>
            <Kept income={income} spent={spent} />
            {month === thisMonth() && (
              <Load<Entry[]> path={`entries/${addMonths(month, -1)}`}>
                {(entries) => <ByNowLastMonth entries={entries} />}
              </Load>
            )}
            <MonthBars
              title="Spent each month"
              page="spending"
              months={months}
            />
            {envelopes.length === 0 ? (
              <p>Nothing was spent this month or the one before.</p>
            ) : (
              <>
                <EnvelopeBars
                  month={month}
                  before={`in ${monthName(addMonths(month, -1))}`}
                  envelopes={envelopes}
                />
                <a href="#/shops">
                  Something in the wrong place? Sort your shops
                </a>
              </>
            )}
            <Load<Entry[]> path={`entries/${month}`}>
              {(entries) => <Places entries={entries} />}
            </Load>
            <MonthBars
              title="In all accounts after each month"
              page="spending"
              months={balances}
            />
            <LastsFor
              money={balances.at(-1)?.total ?? 0}
              usual={usualSpending(months.slice(0, -1))}
            />
          </>
        )}
      </Load>
      <div className="more">
        <a href="#/bank-file">Add a bank file</a>
        <a href={`#/year/${month}`}>See a whole year</a>
      </div>
    </main>
  );
}

/** Invites somebody who is looking around to use their own money. */
function ExampleNote() {
  const path = `budget/${thisMonth()}`;
  const { data } = useQuery({
    queryKey: [path],
    queryFn: () => get<Budget>(path),
  });

  return (
    data?.isExample && (
      <section className="card">
        <p>This is example money. See where your own went:</p>
        <a className="button" href="#/bank-file">
          Use my bank file
        </a>
        <a href="#/how">How this app works</a>
        <a href="#/built">How it was built</a>
      </section>
    )
  );
}

/** Something to compare a month that isn't over with. */
function ByNowLastMonth({ entries }: { entries: Entry[] }) {
  const day = today().slice(-2);
  const spent = spentOn(entries.filter(({ date }) => date.slice(-2) <= day));

  return (
    spent > 0 && (
      <p>By this day last month, {formatMoney(spent)} had gone out.</p>
    )
  );
}

/** How long the money in all accounts pays for what the household usually spends. */
function LastsFor({ money, usual }: { money: number; usual: number }) {
  const months = money / usual;
  const weeks = Math.floor((money * 52) / (usual * 12));

  return (
    usual > 0 &&
    weeks > 0 && (
      <p>
        You usually spend about {formatMoney(usual)} a month. With nothing more
        coming in, this money lasts about{' '}
        {months < 2 ? count(weeks, 'week') : count(Math.floor(months), 'month')}
        .
      </p>
    )
  );
}

function count(amount: number, what: string): string {
  return `${String(amount)} ${what}${amount === 1 ? '' : 's'}`;
}

const mostPlaces = 5;

/** Where the most was spent, going by what the entries say. Numbers don't count, because banks add receipt numbers. */
function Places({ entries }: { entries: Entry[] }) {
  const places = new Map<
    string,
    { name: string; spent: number; times: number }
  >();

  for (const { kind, description, amount } of entries) {
    const words = description
      .replace(/\P{L}+/gu, ' ')
      .trim()
      .toLowerCase();

    if (words && (kind === 'Spending' || kind === 'Refund')) {
      const place = places.get(words) ?? {
        name: description,
        spent: 0,
        times: 0,
      };
      places.set(words, {
        ...place,
        spent: place.spent + (kind === 'Spending' ? amount : -amount),
        times: place.times + 1,
      });
    }
  }

  const top = [...places.values()]
    .filter(({ spent }) => spent > 0)
    .sort((a, b) => b.spent - a.spent)
    .slice(0, mostPlaces);

  return (
    top.length > 0 && (
      <section className="group">
        <h2>Most spent on</h2>
        <ul className="rows">
          {top.map(({ name, spent, times }) => (
            <li key={name}>
              <a
                className="row"
                href={`#/find/${encodeURIComponent(longestWord(name))}`}
              >
                <span>{name}</span>
                <strong>{formatMoney(spent)}</strong>
                <small>
                  {times === 1 ? '1 entry' : `${String(times)} entries`}
                </small>
              </a>
            </li>
          ))}
        </ul>
      </section>
    )
  );
}

/** What to look for to find every entry like it, however each one writes its numbers and punctuation. */
function longestWord(name: string): string {
  return name
    .split(/\P{L}+/u)
    .reduce((longest, word) => (word.length > longest.length ? word : longest));
}

export function Kept({ income, spent }: { income: number; spent: number }) {
  return (
    <dl className="card">
      <dt>Came in</dt>
      <dd>{formatMoney(income)}</dd>
      <dt>Went out</dt>
      <dd>{formatMoney(spent)}</dd>
      <dt>Kept</dt>
      <dd>{formatMoney(income - spent)}</dd>
    </dl>
  );
}

export function EnvelopeBars({
  month,
  before,
  envelopes,
}: {
  month: string;
  /** When the amounts to compare with were spent, such as "in May 2026". */
  before: string;
  envelopes: SpendingReport['envelopes'];
}) {
  const most = Math.max(...envelopes.map(({ spent }) => spent), 1);

  return (
    <ul className="rows">
      {envelopes.map(({ id, name, spent, spentBefore }) => (
        <li key={id}>
          <a className="row" href={`#/envelope/${id}/${month}`}>
            <span>{name}</span>
            <strong>{formatMoney(spent)}</strong>
            <progress
              aria-hidden="true"
              max={most}
              value={Math.max(spent, 0)}
            />
            <small>
              {formatMoney(spentBefore)} {before}
            </small>
          </a>
        </li>
      ))}
    </ul>
  );
}
