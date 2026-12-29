import { useState } from 'react';
import { formatDollars } from './money';

type Pot = 'unassigned' | 'groceries' | 'fun';

interface Happened {
  what: string;
  changes: Partial<Record<Pot, number>>;
  /** Spending and pay can be undone. The number is which one an undo takes back. */
  canUndo?: boolean;
  undoes?: number;
}

const pots = (): { pot: Pot; name: string }[] => [
  { pot: 'unassigned', name: 'Unassigned' },
  { pot: 'groceries', name: 'Groceries' },
  { pot: 'fun', name: 'Fun' },
];

const start = (): Happened[] => [
  { what: 'Pay came in: $200', changes: { unassigned: 200_00 }, canUndo: true },
  {
    what: 'Put $100 in Groceries',
    changes: { unassigned: -100_00, groceries: 100_00 },
  },
  {
    what: 'Spent $30 on groceries',
    changes: { groceries: -30_00 },
    canUndo: true,
  },
];

const actions = (): { button: string; event: Happened }[] => [
  {
    button: 'Put $50 in Groceries',
    event: {
      what: 'Put $50 in Groceries',
      changes: { unassigned: -50_00, groceries: 50_00 },
    },
  },
  {
    button: 'Put $50 in Fun',
    event: {
      what: 'Put $50 in Fun',
      changes: { unassigned: -50_00, fun: 50_00 },
    },
  },
  {
    button: 'Spend $30 on groceries',
    event: {
      what: 'Spent $30 on groceries',
      changes: { groceries: -30_00 },
      canUndo: true,
    },
  },
  {
    button: 'Get paid $100',
    event: {
      what: 'Pay came in: $100',
      changes: { unassigned: 100_00 },
      canUndo: true,
    },
  },
];

/** Works out one balance from nothing but what happened. */
function replay(events: Happened[], pot: Pot): number {
  const undone = events.map((event) => event.undoes);

  return events
    .filter((_, index) => !undone.includes(index))
    .reduce((total, { changes }) => total + (changes[pot] ?? 0), 0);
}

/** A small model of how the app saves what happens. It never touches the visitor's own budget. */
export function HowModel() {
  const [events, setEvents] = useState(start);
  const [seen, setSeen] = useState(events.length);
  const [said, setSaid] = useState('');
  const undone = events.map((event) => event.undoes);
  const last = events.findLastIndex(
    ({ canUndo }, index) => canUndo && !undone.includes(index),
  );

  const save = (event: Happened, message: string) => {
    setEvents([...events, event]);
    setSeen(events.length + 1);
    setSaid(message);
  };

  const attempt = (event: Happened) => {
    const taken = -(event.changes.unassigned ?? 0);

    if (taken > replay(events, 'unassigned')) {
      setSeen(events.length);
      setSaid(
        `Refused: ${event.what}. You don’t have that much unassigned money, so nothing was saved.`,
      );
    } else {
      save(
        event,
        `Saved: ${event.what}. Every balance was worked out again from the list.`,
      );
    }
  };

  return (
    <section className="card">
      <ul className="pots">
        {pots().map(({ pot, name }) => (
          <li key={pot}>
            <Envelope isFull={replay(events.slice(0, seen), pot) > 0} />
            <strong>{formatDollars(replay(events.slice(0, seen), pot))}</strong>
            <span>{name}</span>
          </li>
        ))}
      </ul>
      <div className="kinds">
        {actions().map(({ button, event }) => (
          <button
            key={button}
            type="button"
            onClick={() => {
              attempt(event);
            }}
          >
            {button}
          </button>
        ))}
        <button
          type="button"
          disabled={last < 0}
          onClick={() => {
            const what = `Undone: ${events[last]?.what ?? ''}`;
            save(
              { what, changes: {}, undoes: last },
              `${what}. It stays on the list, but no longer counts.`,
            );
          }}
        >
          Undo last pay or purchase
        </button>
      </div>
      <p role="status">{said}</p>
      <h2>What the app saves</h2>
      <ol className="happened">
        {events.map(({ what }, index) => (
          <li key={index} className={index < seen ? undefined : 'muted'}>
            {what}
          </li>
        ))}
      </ol>
      <label>
        Look back
        <input
          type="range"
          min={1}
          max={events.length}
          value={seen}
          aria-valuetext={`after ${String(seen)} of ${String(events.length)}`}
          onChange={(event) => {
            setSeen(Number(event.target.value));
            setSaid('The app shows any past day the same way: it stops there.');
          }}
        />
      </label>
    </section>
  );
}

function Envelope({ isFull }: { isFull: boolean }) {
  return (
    <svg viewBox="0 0 120 108" aria-hidden="true">
      <path className="flap" d="M8 48L60 14L112 48V104H8z" />
      {isFull && (
        <rect className="note" x="22" y="22" width="76" height="70" rx="3" />
      )}
      <path
        className="front"
        d="M8 48L60 82L112 48V102Q112 106 108 106H12Q8 106 8 102z"
      />
    </svg>
  );
}
