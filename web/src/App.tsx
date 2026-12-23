import { useQuery } from '@tanstack/react-query';
import { AccountPage } from './AccountPage';
import { AccountsPage } from './AccountsPage';
import { ActivityPage } from './ActivityPage';
import { AddPage } from './AddPage';
import { get, Problem } from './api';
import { BudgetPage } from './BudgetPage';
import { thisMonth } from './dates';
import { EnvelopePage } from './EnvelopePage';
import { useRoute } from './route';
import { SignIn } from './SignIn';

const tabs = [
  { page: 'budget', name: 'Budget' },
  { page: 'accounts', name: 'Accounts' },
  { page: 'add', name: 'Add' },
  { page: 'activity', name: 'Activity' },
];

export function App() {
  const route = useRoute();
  const { data, error } = useQuery({
    queryKey: ['auth/me'],
    queryFn: () => get('auth/me'),
  });

  if (error instanceof Problem && error.status === 401) {
    return <SignIn />;
  }

  if (!data) {
    return (
      <main>
        {error ? (
          <p role="alert">{error.message}</p>
        ) : (
          <p className="muted">Loading…</p>
        )}
      </main>
    );
  }

  return (
    <>
      <Page route={route} />
      <nav aria-label="Main">
        {tabs.map(({ page, name }) => (
          <a
            key={page}
            href={`#/${page}`}
            aria-current={route[0] === page ? 'page' : undefined}
          >
            {name}
          </a>
        ))}
      </nav>
    </>
  );
}

function Page({ route: [page, first, second] }: { route: string[] }) {
  switch (page) {
    case 'accounts':
      return <AccountsPage />;
    case 'account':
      return <AccountPage id={String(first)} />;
    case 'add':
      return <AddPage />;
    case 'activity':
      return <ActivityPage month={monthOf(first)} />;
    case 'envelope':
      return <EnvelopePage id={String(first)} month={monthOf(second)} />;
    default:
      return <BudgetPage month={monthOf(first)} />;
  }
}

/** The month in the address, or this month when there is none or it isn't one. */
function monthOf(text: string | undefined): string {
  return text && /^\d{4}-(0[1-9]|1[0-2])$/.test(text) ? text : thisMonth();
}
