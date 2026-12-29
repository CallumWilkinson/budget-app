import { Back } from './Back';
import { useQueryClient } from '@tanstack/react-query';
import { useRef, useState } from 'react';
import { ActionForm } from './ActionForm';
import { send } from './api';
import { Load } from './Load';
import { formatMoney } from './money';

interface Shop {
  name: string;
  category: string;
  visits: number;
  spent: number;
}

/** Where every shop's spending goes. Moving one moves all of it, and the next bank file follows. */
export function ShopsPage() {
  const [moved, setMoved] = useState('');

  return (
    <main>
      <title>Sort your shops · Budget Ledger</title>
      <Back />
      <h1>Sort your shops</h1>
      <p>
        Choose where a shop belongs. What you spent there moves, and your next
        bank file follows. A bill keeps the envelope you chose for it.
      </p>
      <p role="status" className={moved && 'card sticky'}>
        {moved}
      </p>
      <Load<{ shops: Shop[]; categories: string[] }> path="shops">
        {({ shops, categories }) =>
          shops.length === 0 ? (
            <p>There is no spending yet. Add a bank file first.</p>
          ) : (
            <ul className="rows">
              {shops.map((shop) => (
                <li key={shop.name} className="bank-row">
                  <ShopRow
                    shop={shop}
                    categories={categories}
                    onMoved={setMoved}
                  />
                </li>
              ))}
            </ul>
          )
        }
      </Load>
    </main>
  );
}

function ShopRow({
  shop: { name, category, visits, spent },
  categories,
  onMoved,
}: {
  shop: Shop;
  categories: string[];
  onMoved: (message: string) => void;
}) {
  const queries = useQueryClient();
  const [chosen, setChosen] = useState<string>();
  const list = useRef<HTMLSelectElement>(null);

  return (
    <>
      <label>
        <span>{name}</span>
        <strong>{formatMoney(spent)}</strong>
        <small>{visits === 1 ? '1 entry' : `${String(visits)} entries`}</small>
        <select
          ref={list}
          value={chosen ?? category}
          onChange={(event) => {
            const { value } = event.target;
            setChosen(value === category ? undefined : value);
          }}
        >
          {[...new Set([category, ...categories])].map((each) => (
            <option key={each}>{each}</option>
          ))}
        </select>
      </label>
      {/* A button, because the arrow keys change the list before anybody has chosen. */}
      {chosen && chosen !== category && (
        <ActionForm
          button={`Move to ${chosen}`}
          action={async () => {
            const next = list.current
              ?.closest('li')
              ?.nextElementSibling?.querySelector('select');
            onMoved('');
            await send('shops', { shop: name, category: chosen }, 'PUT');
            // Before the choice is forgotten, or the old category would show for a moment.
            await queries.invalidateQueries({ queryKey: ['shops'] });
            setChosen(undefined);
            onMoved(`${name} moved to ${chosen}.`);
            // The button goes away and the shop can move down the list, so the keyboard goes on to the next shop.
            (next ?? list.current)?.focus();
          }}
        />
      )}
    </>
  );
}
