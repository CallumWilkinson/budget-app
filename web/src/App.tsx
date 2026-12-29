import {
  QueryClientProvider,
  useQuery,
  useQueryClient,
} from '@tanstack/react-query';
import { useEffect, useState, type ReactNode } from 'react';
import { AccountPage } from './AccountPage';
import { AccountsPage } from './AccountsPage';
import { ActivityPage } from './ActivityPage';
import { AddPage } from './AddPage';
import { AheadPage } from './AheadPage';
import { BackupPage } from './BackupPage';
import { BankFilePage } from './BankFilePage';
import { get, Problem } from './api';
import { BillPage } from './BillPage';
import { BillsPage } from './BillsPage';
import { BudgetPage } from './BudgetPage';
import { thisMonth, today } from './dates';
import { BuiltPage } from './BuiltPage';
import { ChangesPage } from './ChangesPage';
import { isBrowserEdition } from './edition';
import { EnvelopePage } from './EnvelopePage';
import { FindPage } from './FindPage';
import { AgainPage, FixPage } from './FixPage';
import { HistoryPage } from './HistoryPage';
import { HomePage } from './HomePage';
import { HowPage } from './HowPage';
import { ChooseAccount, ImportPage } from './ImportPage';
import { MorePage } from './MorePage';
import { PasswordPage } from './PasswordPage';
import { PrivacyPage } from './PrivacyPage';
import { createQueries } from './queries';
import { tabOf, useRoute } from './route';
import { PutAwayPage } from './PutAwayPage';
import { SentCounter } from './SentCounter';
import { SharePage } from './SharePage';
import { ShareOutPage } from './ShareOutPage';
import { ShopsPage } from './ShopsPage';
import { SignIn } from './SignIn';
import { SpendingPage } from './SpendingPage';
import { SplitPage } from './SplitPage';
import { WhyPage } from './WhyPage';
import { YearPage } from './YearPage';

const tabs = [
  { page: 'spending', name: 'Spending' },
  { page: 'budget', name: 'Budget' },
  { page: 'activity', name: 'Activity' },
  { page: 'more', name: 'More' },
];

/** What is only true without a server, where the budget stays on the visitor's computer. */
const browserPages: Record<'home' | 'private' | 'why', ReactNode> = {
  home: <HomePage />,
  private: <PrivacyPage />,
  why: <WhyPage />,
};

/** Tells the app's other tabs, which would otherwise keep showing money until they are next used. */
const signedOut = new BroadcastChannel('signed-out');

/** Without a server there is nobody to sign in: the budget belongs to whoever uses this browser. */
export function App() {
  return isBrowserEdition() ? <SignedIn /> : <ServerApp />;
}

function ServerApp() {
  const queries = useQueryClient();
  const [page] = useRoute();
  const { data: person, error } = useQuery({
    queryKey: ['auth/me'],
    queryFn: getPerson,
  });

  useEffect(() => {
    signedOut.onmessage = () => {
      queries.setQueryData(['auth/me'], null);
    };
  }, [queries]);

  if (person) {
    return (
      <SignedIn
        key={person.email}
        onRefused={() => {
          // Ask again who is signed in, because a late answer may be about the last person.
          void queries.invalidateQueries({ queryKey: ['auth/me'] });
        }}
        onSignedOut={() => {
          queries.setQueryData(['auth/me'], null);
          signedOut.postMessage(null);
        }}
      />
    );
  }

  return (
    <main className="sign-in">
      {error && <p role="alert">{error.message}</p>}
      {person === null && <SignIn key={page} />}
      {person === undefined && !error && <p className="muted">Loading…</p>}
    </main>
  );
}

/** Who is signed in, or null when nobody is. */
async function getPerson(): Promise<{ email: string } | null> {
  try {
    return await get<{ email: string }>('auth/me');
  } catch (error) {
    if (error instanceof Problem && error.status === 401) {
      return null;
    }

    throw error;
  }
}

/** Everything one person sees. It keeps its own copy of their data, so that the next person can never see it. */
function SignedIn({
  onRefused,
  onSignedOut,
}: {
  onRefused?: () => void;
  onSignedOut?: () => void;
}) {
  const [queries] = useState(() => createQueries(onRefused));
  const route = useRoute();
  const address = route.join('/');

  useEffect(() => {
    window.scrollTo(0, 0);
  }, [address]);

  return (
    <QueryClientProvider client={queries}>
      <Header route={route} />
      <Page route={route} onSignedOut={onSignedOut} />
      <footer>
        {isBrowserEdition() && <SentCounter />}
        <Tabs page={route[0]} />
      </footer>
    </QueryClientProvider>
  );
}

/** The pages about the app have none. The first one is the exception when it can't open, because then nothing else does. */
function useHasTabs(page = ''): boolean {
  const path = `budget/${thisMonth()}`;
  const isLanding = isBrowserEdition() && page === 'home';
  const { isError } = useQuery({
    queryKey: [path],
    queryFn: () => get(path),
    enabled: isLanding,
  });

  if (isLanding) {
    return isError;
  }

  // A server shows the budget in place of some of them.
  const isBudget = !isBrowserEdition() && page in browserPages;

  return isBudget || tabOf(page) !== 'home';
}

/** The same tabs again, in a menu at the top right. */
function Header({ route }: { route: string[] }) {
  const [page] = route;

  return (
    useHasTabs(page) && (
      <header>
        <strong>Budget Ledger</strong>
        <button type="button" aria-label="Menu" popoverTarget="menu">
          ☰
        </button>
        <nav
          // A new page starts with the menu closed, also when the browser's back button opened it.
          key={route.join('/')}
          id="menu"
          aria-label="Menu"
          popover="auto"
          onClick={(event) => {
            event.currentTarget.hidePopover();
          }}
        >
          <TabLinks page={page} />
        </nav>
      </header>
    )
  );
}

function Tabs({ page }: { page: string | undefined }) {
  return (
    useHasTabs(page) && (
      <nav aria-label="Main">
        <TabLinks page={page} />
      </nav>
    )
  );
}

function TabLinks({ page: current }: { page: string | undefined }) {
  return tabs.map(({ page, name }) => (
    <a
      key={page}
      href={`#/${page}`}
      aria-current={tabOf(current) === page || undefined}
    >
      {name}
    </a>
  ));
}

function Page({
  route: [page, first, second],
  onSignedOut,
}: {
  route: string[];
  onSignedOut?: (() => void) | undefined;
}) {
  switch (page) {
    case 'more':
      return <MorePage onSignedOut={onSignedOut} />;
    case 'accounts':
      return <AccountsPage />;
    case 'account':
      return <AccountPage id={String(first)} month={monthOf(second)} />;
    case 'import':
      return <ImportPage accountId={String(first)} />;
    case 'check-file':
      return <ChooseAccount />;
    case 'add':
      return <AddPage />;
    case 'split':
      return <SplitPage />;
    case 'fix':
      return <FixPage id={String(second)} month={monthOf(first)} />;
    case 'again':
      return <AgainPage id={String(second)} month={monthOf(first)} />;
    case 'put-away':
      return <PutAwayPage />;
    case 'bills':
      return <BillsPage />;
    case 'ahead':
      return <AheadPage />;
    case 'bill':
      return <BillPage id={String(first)} due={String(second)} />;
    case 'activity':
      return <ActivityPage month={monthOf(first)} />;
    case 'find':
      return <FindPage text={textOf(first)} />;
    case 'spending':
      return <SpendingPage month={monthOf(first)} />;
    case 'year':
      return <YearPage month={monthOf(first)} />;
    case 'changes':
      return <ChangesPage />;
    case 'history':
      return <HistoryPage day={first ?? today()} />;
    case 'home':
    case 'private':
    case 'why':
      return isBrowserEdition() ? (
        browserPages[page]
      ) : (
        <BudgetPage month={thisMonth()} />
      );
    case 'how':
      return <HowPage />;
    case 'password':
      return <PasswordPage />;
    case 'built':
      return <BuiltPage />;
    case 'backup':
      return <BackupPage />;
    case 'bank-file':
      return <BankFilePage />;
    case 'shops':
      return <ShopsPage />;
    case 'share':
      return <SharePage />;
    case 'share-out':
      return <ShareOutPage month={monthOf(first)} />;
    case 'join':
      return (
        <main>
          <p>
            This invite is for somebody new. To use it yourself, sign out, open
            it again and create a new account.
          </p>
        </main>
      );
    case 'envelope':
      return <EnvelopePage id={String(first)} month={monthOf(second)} />;
    default:
      return <BudgetPage month={monthOf(first)} />;
  }
}

/** The words in the address, or the address as it is when somebody broke it. */
function textOf(text = ''): string {
  try {
    return decodeURIComponent(text).trim();
  } catch {
    return text;
  }
}

/** The month in the address, or this month when there is none or it isn't one. */
function monthOf(text: string | undefined): string {
  return text && /^\d{4}-(0[1-9]|1[0-2])$/.test(text) ? text : thisMonth();
}
