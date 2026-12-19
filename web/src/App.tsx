import { useQuery } from '@tanstack/react-query';
import { fetchAppInfo } from './api';

export function App() {
  const { data, isPending, isError } = useQuery({
    queryKey: ['app-info'],
    queryFn: fetchAppInfo,
  });

  return (
    <main>
      <h1>budget-ledger</h1>
      <section className="card" aria-live="polite">
        {isPending && <p className="muted">Connecting…</p>}
        {isError && <p className="status-error">Can’t reach the server.</p>}
        {data && (
          <p>
            Connected to <strong>{data.name}</strong>. Budgeting in{' '}
            <strong>{data.currency}</strong>.
          </p>
        )}
      </section>
    </main>
  );
}
