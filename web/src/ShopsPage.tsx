import { useMutation, useQueryClient } from '@tanstack/react-query';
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
  return (
    <main>
      <title>Sort your shops · Budget Ledger</title>
      <a href="#/spending">‹ Spending</a>
      <h1>Sort your shops</h1>
      <p>
        Choose where a shop belongs. Everything you ever spent there moves, and
        your next bank file follows.
      </p>
      <Load<{ shops: Shop[]; categories: string[] }> path="shops">
        {({ shops, categories }) =>
          shops.length === 0 ? (
            <p>There is no spending yet. Add a bank file first.</p>
          ) : (
            <ul className="rows">
              {shops.map((shop) => (
                <li key={shop.name} className="bank-row">
                  <ShopRow shop={shop} categories={categories} />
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
}: {
  shop: Shop;
  categories: string[];
}) {
  const queries = useQueryClient();
  const { mutate, error, isPending, variables } = useMutation({
    mutationFn: (to: string) =>
      send('shops', { shop: name, category: to }, 'PUT'),
    onSettled: () => queries.invalidateQueries(),
  });

  return (
    <label>
      <span>{name}</span>
      <strong>{formatMoney(spent)}</strong>
      <small>{visits === 1 ? '1 entry' : `${String(visits)} entries`}</small>
      <select
        value={isPending ? variables : category}
        disabled={isPending}
        onChange={(event) => {
          mutate(event.target.value);
        }}
      >
        {[...new Set([category, ...categories])].map((each) => (
          <option key={each}>{each}</option>
        ))}
      </select>
      {error && <p role="alert">{error.message}</p>}
    </label>
  );
}
