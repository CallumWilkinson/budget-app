import { onlineManager } from '@tanstack/react-query';
import { act, fireEvent, screen } from '@testing-library/react';
import { fill, open, press, refusal, rows, saved, serve } from './test-setup';

const everyday = {
  id: 'a1',
  name: 'Everyday',
  openedOn: '2026-12-01',
  balance: 100000,
};

describe('signing in', () => {
  it('Given nobody is signed in, When the app opens, Then it asks for an email and password', async () => {
    // Given
    serve({ 'GET auth/me': refusal(401) });

    // When
    open();

    // Then
    expect(
      await screen.findByRole('button', { name: 'Sign in' }),
    ).toBeInTheDocument();
  });

  it('Given somebody with an account, When they sign in, Then their details are sent', async () => {
    // Given
    const sent = serve({ 'GET auth/me': refusal(401) });
    open();

    // When
    await fill('Email', 'callum@example.com');
    await fill('Password', 'correct horse battery');
    await press('Sign in');

    // Then
    expect(await saved(sent)).toEqual([
      {
        method: 'POST',
        path: 'auth/login',
        body: {
          email: 'callum@example.com',
          password: 'correct horse battery',
        },
      },
    ]);
  });

  it('Given somebody new, When they create an account, Then it is a sign-up that is sent', async () => {
    // Given
    const sent = serve({ 'GET auth/me': refusal(401) });
    open();

    // When
    await press('Create a new account');
    await fill('Email', 'new@example.com');
    await fill('Password (at least 12 characters)', 'correct horse battery');
    await press('Create account');

    // Then
    expect((await saved(sent)).map(({ path }) => path)).toEqual([
      'auth/register',
    ]);
  });

  it('Given somebody on the sign-up form, When they already have an account, Then they can go back to signing in', async () => {
    // Given
    serve({ 'GET auth/me': refusal(401) });
    open();
    await press('Create a new account');

    // When
    await press('I already have an account');

    // Then
    expect(await screen.findByLabelText('Password')).toHaveAttribute(
      'autocomplete',
      'current-password',
    );
  });

  it('Given a wrong password, When signing in, Then the server’s reason shows', async () => {
    // Given
    serve({
      'GET auth/me': refusal(401),
      'POST auth/login': refusal(401, 'That didn’t match.'),
    });
    open();

    // When
    await fill('Email', 'callum@example.com');
    await fill('Password', 'wrong');
    await press('Sign in');

    // Then
    expect(await screen.findByRole('alert')).toHaveTextContent(
      'That didn’t match.',
    );
  });

  it('Given somebody signs out, When another person signs in on the same phone, Then the first one’s money never shows', async () => {
    // Given
    serve({ 'GET accounts': [everyday] });
    open('accounts');
    await screen.findByText('Everyday');
    serve({ 'GET auth/me': refusal(401), 'GET accounts': refusal(401) });
    window.location.hash = '#/more';
    await press('Sign out');
    await screen.findByLabelText('Password');
    serve({ 'GET accounts': refusal(500) });

    // When
    await fill('Email', 'somebody.else@example.com');
    await fill('Password', 'correct horse battery');
    await press('Sign in');
    await screen.findByRole('heading', { name: 'More' });
    window.location.hash = '#/accounts';
    await screen.findByRole('heading', { name: 'Accounts' });

    // Then
    expect(screen.queryByText('Everyday')).not.toBeInTheDocument();
  });

  it('Given somebody signed in, When they sign out, Then the server is told', async () => {
    // Given
    const sent = serve({});
    open('more');

    // When
    await press('Sign out');

    // Then
    expect(await saved(sent)).toEqual([
      { method: 'POST', path: 'auth/logout', body: {} },
    ]);
  });

  it('Given somebody signed in, When they change their password, Then both passwords are sent', async () => {
    // Given
    const sent = serve({ 'GET accounts': [] });
    open('password');
    await fill('Current password', 'correct horse battery');
    await fill('New password (at least 12 characters)', 'battery staple too');

    // When
    await press('Change password');
    await screen.findByText('Changed. Your other devices are signed out.');

    // Then
    expect(sent).toEqual([
      {
        method: 'PUT',
        path: 'auth/password',
        body: { current: 'correct horse battery', new: 'battery staple too' },
      },
    ]);
  });

  it('Given a new password is on its way, When somebody tries to sign out, Then they have to wait, because the answer would sign them in again', async () => {
    // Given
    serve({
      'GET accounts': [],
      'PUT auth/password': new Promise(() => undefined),
    });
    open('password');
    await fill('Current password', 'correct horse battery');
    await fill('New password (at least 12 characters)', 'battery staple too');
    await press('Change password');

    // When
    window.location.hash = '#/more';

    // Then
    expect(
      await screen.findByRole('button', { name: 'Sign out' }),
    ).toBeDisabled();
  });

  it('Given the server can’t be reached, When the app opens, Then it says so', async () => {
    // Given
    serve({ 'GET auth/me': new Error('Network down') });

    // When
    open();

    // Then
    expect(await screen.findByRole('alert')).toHaveTextContent(
      'Can’t reach the server. Check your connection and try again.',
    );
  });

  it('Given somebody signed out in another tab, When this one refreshes, Then it asks them to sign in', async () => {
    // Given
    serve({ 'GET accounts': [everyday] });
    open('accounts');
    await screen.findByText('Everyday');
    serve({ 'GET auth/me': refusal(401), 'GET entries/2026-12': refusal(401) });

    // When
    window.location.hash = '#/activity';

    // Then
    expect(
      await screen.findByRole('button', { name: 'Sign in' }),
    ).toBeInTheDocument();
  });

  it('Given somebody signed in again, When a late answer says they aren’t, Then they stay signed in', async () => {
    // Given
    serve({ 'GET accounts': [everyday], 'GET entries/2026-12': refusal(401) });
    open('activity');

    // When
    await screen.findByRole('alert');
    window.location.hash = '#/accounts';

    // Then
    expect(await screen.findByText('Everyday')).toBeInTheDocument();
  });

  it('Given the connection drops, When signing out, Then no money is left on the screen', async () => {
    // Given
    serve({ 'GET accounts': [everyday] });
    open('accounts');
    await screen.findByText('Everyday');
    const lost = new Error('Network down');
    serve({ 'GET auth/me': lost, 'GET accounts': lost });
    window.location.hash = '#/more';

    // When
    await press('Sign out');
    await screen.findByRole('button', { name: 'Sign in' });

    // Then
    expect(screen.queryByText('Everyday')).not.toBeInTheDocument();
  });

  it('Given money on the screen, When somebody signs out in another tab, Then it disappears without being touched', async () => {
    // Given
    serve({ 'GET accounts': [everyday] });
    open('accounts');
    await screen.findByText('Everyday');
    const otherTab = new BroadcastChannel('signed-out');

    // When
    otherTab.postMessage(null);
    await screen.findByRole('button', { name: 'Sign in' });
    otherTab.close();

    // Then
    expect(screen.queryByText('Everyday')).not.toBeInTheDocument();
  });

  it('Given somebody else signed in from another tab, When this one is looked at again, Then the first one’s money is gone', async () => {
    // Given
    serve({ 'GET accounts': [everyday] });
    open('accounts');
    await screen.findByText('Everyday');
    serve({
      'GET auth/me': { email: 'somebody.else@example.com' },
      'GET accounts': [],
    });

    // When
    fireEvent(document, new Event('visibilitychange', { bubbles: true }));
    await screen.findByText('$0.00');

    // Then
    expect(screen.queryByText('Everyday')).not.toBeInTheDocument();
  });

  it('Given the server is slow, When the app opens, Then it says it is loading', () => {
    // Given
    vi.stubGlobal('fetch', () => new Promise(() => undefined));

    // When
    open();

    // Then
    expect(screen.getByText('Loading…')).toBeInTheDocument();
  });

  it('Given nobody is signed in, When the app has asked, Then it no longer says it is loading', async () => {
    // Given
    serve({ 'GET auth/me': refusal(401) });

    // When
    open();
    await screen.findByLabelText('Email');

    // Then
    expect(screen.queryByText('Loading…')).not.toBeInTheDocument();
  });

  it('Given the server can’t be reached, When the app says so, Then it no longer says it is loading', async () => {
    // Given
    serve({ 'GET auth/me': refusal(500) });

    // When
    open();
    await screen.findByRole('alert');

    // Then
    expect(screen.queryByText('Loading…')).not.toBeInTheDocument();
  });
});

describe('getting around', () => {
  it('Given no address, When the app opens, Then it shows this month’s budget', async () => {
    // Given
    serve({ 'GET accounts': [] });

    // When
    open();

    // Then
    expect(
      await screen.findByRole('link', { current: true }),
    ).toHaveAccessibleName('Budget');
  });

  it('Given an address with something that isn’t a month, When it opens, Then it shows this month', async () => {
    // Given
    serve({ 'GET accounts': [] });

    // When
    open('budget/2026-13');

    // Then
    expect(await screen.findByRole('heading', { level: 1 })).toHaveTextContent(
      'December 2026',
    );
  });

  it('Given an earlier month in the address, When it opens, Then it shows that month', async () => {
    // Given
    serve({ 'GET accounts': [] });

    // When
    open('budget/2026-09');

    // Then
    expect(await screen.findByRole('heading', { level: 1 })).toHaveTextContent(
      'September 2026',
    );
  });

  it('Given any page, When it opens, Then the four tabs lead to the main pages', async () => {
    // Given
    serve({ 'GET accounts': [] });

    // When
    open();
    const tabs = await screen.findByRole('navigation');

    // Then
    expect(
      [...tabs.querySelectorAll('a')].map((tab) => [
        tab.textContent,
        tab.getAttribute('href'),
      ]),
    ).toEqual([
      ['Spending', '#/spending'],
      ['Budget', '#/budget'],
      ['Activity', '#/activity'],
      ['More', '#/more'],
    ]);
  });

  it('Given December, When the arrows are read, Then they lead to the months either side', async () => {
    // Given
    serve({ 'GET accounts': [] });

    // When
    open('budget/2026-12');
    await screen.findByRole('heading', { level: 1 });

    // Then
    expect([
      screen.getByRole('link', { name: 'November 2026' }).getAttribute('href'),
      screen.getByRole('link', { name: 'January 2027' }).getAttribute('href'),
    ]).toEqual(['#/budget/2026-11', '#/budget/2027-01']);
  });

  it('Given one page, When the address changes, Then the other page shows', async () => {
    // Given
    serve({ 'GET accounts': [], 'GET entries/2026-12': [] });
    open('accounts');
    await screen.findByRole('heading', { name: 'Accounts' });

    // When
    window.location.hash = '#/activity';

    // Then
    expect(
      await screen.findByText('Nothing recorded this month.'),
    ).toBeInTheDocument();
  });

  it('Given a page can’t load, When it opens, Then it says why', async () => {
    // Given
    serve({ 'GET accounts': refusal(500) });

    // When
    open('accounts');

    // Then
    expect(await screen.findByRole('alert')).toHaveTextContent(
      'Something went wrong. Try again.',
    );
  });

  it('Given the server is slow, When a page opens, Then that page says it is loading', async () => {
    // Given
    serve({ 'GET accounts': new Promise(() => undefined) });

    // When
    open('accounts');
    await screen.findByRole('navigation');

    // Then
    expect(screen.getByText('Loading…')).toBeInTheDocument();
  });

  it('Given a page that loads, When it shows, Then it no longer says it is loading', async () => {
    // Given
    serve({ 'GET accounts': [everyday] });

    // When
    open('accounts');
    await screen.findByText('Everyday');

    // Then
    expect(screen.queryByText('Loading…')).not.toBeInTheDocument();
  });

  it('Given a page can’t load, When it says why, Then it no longer says it is loading', async () => {
    // Given
    serve({ 'GET accounts': refusal(500) });

    // When
    open('accounts');
    await screen.findByRole('alert');

    // Then
    expect(screen.queryByText('Loading…')).not.toBeInTheDocument();
  });

  it('Given the phone says it is offline, When a page opens anyway, Then it is asked for instead of waiting', async () => {
    // Given
    serve({ 'GET accounts': [everyday] });
    onlineManager.setOnline(false);

    // When
    open('accounts');

    // Then
    expect(await screen.findByText('Everyday')).toBeInTheDocument();
  });

  it('Given the phone says it is offline, When something is saved, Then it is sent now and not silently later', async () => {
    // Given
    const sent = serve({ 'GET accounts': [] });
    open('accounts');
    await fill('Name', 'Savings');
    await fill('How much', '5');
    onlineManager.setOnline(false);

    // When
    await press('Add account');

    // Then
    expect(await saved(sent)).toHaveLength(1);
  });

  it('Given the connection drops for a moment, When a page opens, Then it is asked for again', async () => {
    // Given
    serve({ 'GET accounts': new Error('Network down') });
    open('accounts');
    await screen.findByRole('navigation');

    // When
    serve({ 'GET accounts': [everyday] });

    // Then
    expect(await screen.findByText('Everyday')).toBeInTheDocument();
  });

  it('Given something already on screen, When it can’t be refreshed, Then it stays and says so', async () => {
    // Given
    serve({ 'GET accounts': [everyday] });
    open('accounts');
    await screen.findByText('Everyday');
    serve({ 'GET accounts': refusal(500) });

    // When
    await fill('Name', 'Savings');
    await fill('How much', '5');
    await press('Add account');
    const alert = await screen.findByRole('alert');

    // Then
    expect([alert.textContent, await rows()]).toEqual([
      'Something went wrong. Try again.',
      ['Everyday$1,000.00'],
    ]);
  });

  it('Given the connection drops, When something is saved, Then it warns that it may have been saved', async () => {
    // Given
    serve({ 'GET accounts': [], 'POST accounts': new Error('Network down') });
    open('accounts');

    // When
    await fill('Name', 'Savings');
    await fill('How much', '5');
    await press('Add account');

    // Then
    expect(await screen.findByRole('alert')).toHaveTextContent(
      'The connection dropped, so this may already be done. Check before you try again.',
    );
  });

  it('Given a save whose answer never came, When it had been saved, Then the screen shows it', async () => {
    // Given
    serve({ 'GET accounts': [] });
    open('accounts');
    await fill('Name', 'Everyday');
    await fill('How much', '1000');
    serve({
      'GET accounts': [everyday],
      'POST accounts': new Error('Network down'),
    });

    // When
    await press('Add account');

    // Then
    expect(await rows()).toEqual(['Everyday$1,000.00']);
  });

  it('Given a page that couldn’t load, When the connection comes back, Then it loads', async () => {
    // Given
    serve({ 'GET accounts': new Error('Network down') });
    open('accounts');
    await screen.findByRole('alert');
    serve({ 'GET accounts': [everyday] });

    // When
    fireEvent(window, new Event('offline'));
    fireEvent(window, new Event('online'));

    // Then
    expect(await screen.findByText('Everyday')).toBeInTheDocument();
  });

  it('Given a form, When its button is tapped twice, Then it is saved once', async () => {
    // Given
    const sent = serve({ 'GET accounts': [] });
    open('accounts');
    await fill('Name', 'Savings');
    await fill('How much', '5');
    const form = screen.getByLabelText('How much').closest('form');

    // When
    act(() => {
      form?.requestSubmit();
      form?.requestSubmit();
    });

    // Then
    expect(await saved(sent)).toHaveLength(1);
  });

  it('Given a page scrolled down, When another page opens, Then it starts at the top', async () => {
    // Given
    serve({ 'GET accounts': [], 'GET entries/2026-12': [] });
    open('accounts');
    await screen.findByRole('heading', { name: 'Accounts' });
    const scrollTo = vi.fn();
    vi.stubGlobal('scrollTo', scrollTo);

    // When
    window.location.hash = '#/activity';
    await screen.findByText('Nothing recorded this month.');

    // Then
    expect(scrollTo).toHaveBeenCalledExactlyOnceWith(0, 0);
  });

  it('Given the sign-in expired, When something is saved, Then it asks to sign in again', async () => {
    // Given
    serve({ 'GET accounts': [] });
    open('accounts');
    await fill('Name', 'Everyday');
    await fill('How much', '5');
    serve({
      'GET auth/me': refusal(401),
      'GET accounts': refusal(401),
      'POST accounts': refusal(401),
    });

    // When
    await press('Add account');

    // Then
    expect(
      await screen.findByRole('button', { name: 'Sign in' }),
    ).toBeInTheDocument();
  });
});

describe('accounts', () => {
  it('Given two accounts, When listed, Then each balance shows', async () => {
    // Given
    serve({
      'GET accounts': [
        everyday,
        { ...everyday, id: 'a2', name: 'Card', balance: -25050 },
      ],
    });

    // When
    open('accounts');

    // Then
    expect(await rows()).toEqual(['Everyday$1,000.00', 'Card-$250.50']);
  });

  it('Given an account that holds money and one that owes it, When listed, Then the total takes the debt off', async () => {
    // Given
    serve({
      'GET accounts': [
        everyday,
        { ...everyday, id: 'a2', name: 'Card', balance: -25050 },
      ],
    });

    // When
    open('accounts');

    // Then
    expect(await screen.findByText('$749.50')).toBeInTheDocument();
  });

  it('Given a new account, When added, Then its name, balance and today’s date are sent', async () => {
    // Given
    const sent = serve({ 'GET accounts': [] });
    open('accounts');

    // When
    await fill('Name', 'Everyday');
    await fill('How much', '1,000');
    await press('Add account');

    // Then
    expect(await saved(sent)).toEqual([
      {
        method: 'POST',
        path: 'accounts',
        body: {
          name: 'Everyday',
          openingBalance: 100000,
          openedOn: '2026-12-24',
        },
      },
    ]);
  });

  it('Given a credit card, When added, Then what it owes is sent as a negative balance', async () => {
    // Given
    const sent = serve({ 'GET accounts': [] });
    open('accounts');

    // When
    await fill('Name', 'Card');
    await fill('This account', 'yes');
    await fill('How much', '250.50');
    await press('Add account');

    // Then
    expect((await saved(sent))[0]?.body).toMatchObject({
      openingBalance: -25050,
    });
  });

  it('Given a credit card, When what it owes is typed with a minus, Then it is still owed', async () => {
    // Given
    const sent = serve({ 'GET accounts': [] });
    open('accounts');

    // When
    await fill('Name', 'Card');
    await fill('This account', 'yes');
    await fill('How much', '-250.50');
    await press('Add account');

    // Then
    expect((await saved(sent))[0]?.body).toMatchObject({
      openingBalance: -25050,
    });
  });

  it('Given an amount that isn’t one, When added, Then nothing is sent and the form says why', async () => {
    // Given
    const sent = serve({ 'GET accounts': [] });
    open('accounts');

    // When
    await fill('Name', 'Everyday');
    await fill('How much', 'lots');
    await press('Add account');
    const reason = await screen.findByRole('alert');

    // Then
    expect([reason.textContent, sent]).toEqual([
      'Enter an amount such as 12.50.',
      [],
    ]);
  });

  it('Given entries in several accounts, When one is opened, Then money in and out of it shows', async () => {
    // Given
    const entry = { kind: 'Transfer', date: '2026-12-05', amount: 100 };
    serve({
      'GET accounts': [everyday],
      'GET entries/2026-12': [
        { ...entry, id: 'x1', description: 'Out', accountId: 'a1' },
        {
          ...entry,
          id: 'x2',
          description: 'In',
          accountId: 'a2',
          toAccountId: 'a1',
        },
        { ...entry, id: 'x3', description: 'Elsewhere', accountId: 'a2' },
      ],
    });

    // When
    open('account/a1');
    await rows();

    // Then
    expect(
      [...document.querySelectorAll('li summary')].map(
        (row) => row.firstChild?.textContent,
      ),
    ).toEqual(['Out', 'In']);
  });

  it('Given every kind of entry, When the account opens, Then it says what came in and went out', async () => {
    // Given
    const change = { date: '2026-12-05', accountId: 'a1' };
    const away = { ...change, kind: 'Transfer', toAccountId: 'a2' };
    serve({
      'GET accounts': [everyday],
      'GET entries/2026-12': [
        { ...change, id: 'x1', kind: 'Income', amount: 100000 },
        { ...change, id: 'x2', kind: 'Spending', amount: 2000 },
        { ...change, id: 'x3', kind: 'Refund', amount: 300 },
        { ...away, id: 'x4', amount: 40 },
        { ...away, id: 'x5', accountId: 'a2', toAccountId: 'a1', amount: 50 },
        { ...change, id: 'x6', kind: 'Correction', amount: -6 },
        { ...change, id: 'x7', kind: 'Income', accountId: 'a2', amount: 9 },
      ],
    });

    // When
    open('account/a1');

    // Then
    expect(await screen.findByText(/came in and/)).toHaveTextContent(
      '$1,003.50 came in and $20.46 went out.',
    );
  });

  it('Given only pay, When the account opens, Then nothing went out', async () => {
    // Given
    const pay = { kind: 'Income', date: '2026-12-05', accountId: 'a1' };
    serve({
      'GET accounts': [everyday],
      'GET entries/2026-12': [{ ...pay, id: 'x1', amount: 100000 }],
    });

    // When
    open('account/a1');

    // Then
    expect(await screen.findByText(/came in and/)).toHaveTextContent(
      '$1,000.00 came in and $0.00 went out.',
    );
  });

  it('Given an account, When the month before is chosen, Then its entries show', async () => {
    // Given
    serve({
      'GET accounts': [everyday],
      'GET entries/2026-11': [
        {
          id: 'x1',
          kind: 'Spending',
          date: '2026-11-05',
          amount: 100,
          description: 'Old shoes',
          accountId: 'a1',
        },
      ],
    });
    open('account/a1');

    // When
    fireEvent.click(await screen.findByLabelText('November 2026'));

    // Then
    expect(await screen.findByText('Old shoes')).toBeVisible();
  });

  it('Given a card that owes money, When a payment and interest are typed, Then it says when it is paid off', async () => {
    // Given
    serve({ 'GET accounts': [{ ...everyday, balance: -100000 }] });
    open('account/a1');

    // When
    await fill('Paid each month ($)', '500');
    await fill('Interest a year (%), or 0 for none', '12');

    // Then
    expect(screen.getByRole('status')).toHaveTextContent(
      'Paid off in 3 months, in March 2027, if you buy nothing else with it. The interest comes to $15.25.',
    );
  });

  it('Given a card that owes money, When one payment covers it, Then it takes one month', async () => {
    // Given
    serve({ 'GET accounts': [{ ...everyday, balance: -100000 }] });
    open('account/a1');

    // When
    await fill('Paid each month ($)', '1000');
    await fill('Interest a year (%), or 0 for none', '0');

    // Then
    expect(screen.getByRole('status')).toHaveTextContent(
      /^Paid off in 1 month, in January 2027,/,
    );
  });

  it('Given a card that owes money, When the payment is too small, Then it says so', async () => {
    // Given
    serve({ 'GET accounts': [{ ...everyday, balance: -100000 }] });
    open('account/a1');

    // When
    await fill('Paid each month ($)', '1');
    await fill('Interest a year (%), or 0 for none', '0');

    // Then
    expect(screen.getByRole('status')).toHaveTextContent(
      'That takes more than 50 years. Try paying more each month.',
    );
  });

  it('Given a card that owes money, When only a payment is typed, Then nothing is worked out yet', async () => {
    // Given
    serve({ 'GET accounts': [{ ...everyday, balance: -100000 }] });
    open('account/a1');

    // When
    await fill('Paid each month ($)', '100');

    // Then
    expect(screen.getByRole('status')).toBeEmptyDOMElement();
  });

  it('Given a card that owes money, When the interest is negative, Then nothing is worked out', async () => {
    // Given
    serve({ 'GET accounts': [{ ...everyday, balance: -100000 }] });
    open('account/a1');

    // When
    await fill('Paid each month ($)', '100');
    await fill('Interest a year (%), or 0 for none', '-50');

    // Then
    expect(screen.getByRole('status')).toBeEmptyDOMElement();
  });

  it('Given an account that holds money, When it opens, Then there is nothing to pay off', async () => {
    // Given
    serve({ 'GET accounts': [everyday] });

    // When
    open('account/a1');
    await screen.findByText('Match the bank');

    // Then
    expect(screen.queryByText('When will it be paid off?')).toBeNull();
  });

  it('Given an account that doesn’t match the bank, When the bank’s balance is typed, Then it is sent', async () => {
    // Given
    const sent = serve({ 'GET accounts': [everyday] });
    open('account/a1');

    // When
    await fill('How much', '985.20');
    await press('Match the bank');

    // Then
    expect(await saved(sent)).toEqual([
      { method: 'PUT', path: 'accounts/a1/balance', body: { balance: 98520 } },
    ]);
  });

  it('Given a credit card that owes money, When the bank’s balance is typed, Then it is still owed', async () => {
    // Given
    const sent = serve({ 'GET accounts': [{ ...everyday, balance: -5000 }] });
    open('account/a1');

    // When
    await fill('How much', '62');
    await press('Match the bank');

    // Then
    expect((await saved(sent))[0]?.body).toEqual({ balance: -6200 });
  });

  it('Given a card that owed money, When it holds money after a correction, Then the next one starts from that', async () => {
    // Given
    const card = { ...everyday, balance: -5000 };
    serve({ 'GET accounts': [card] });
    open('account/a1');
    await fill('This account', 'no');
    await fill('How much', '20');
    serve({ 'GET accounts': [{ ...card, balance: 2000 }] });

    // When
    await press('Match the bank');
    await screen.findByText('$20.00');

    // Then
    expect(screen.getByLabelText('This account')).toHaveValue('no');
  });

  it('Given an account, When renamed, Then the new name is sent', async () => {
    // Given
    const sent = serve({ 'GET accounts': [everyday] });
    open('account/a1');

    // When
    await fill('New name', 'Bills');
    await press('Rename');

    // Then
    expect(await saved(sent)).toEqual([
      { method: 'PUT', path: 'accounts/a1/name', body: { name: 'Bills' } },
    ]);
  });

  it('Given an account, When closed, Then the app goes back to the list', async () => {
    // Given
    const sent = serve({ 'GET accounts': [everyday] });
    open('account/a1');

    // When
    await press('Close account');
    await screen.findByRole('heading', { name: 'Accounts' });

    // Then
    expect(sent).toEqual([
      { method: 'POST', path: 'accounts/a1/close', body: {} },
    ]);
  });

  it('Given an address of a closed account, When opened, Then it says it is closed', async () => {
    // Given
    serve({ 'GET accounts': [everyday] });

    // When
    open('account/old');

    // Then
    expect(
      await screen.findByText('This account is closed.'),
    ).toBeInTheDocument();
  });
});

describe('adding entries', () => {
  const answers = {
    'GET accounts': [everyday, { ...everyday, id: 'a2', name: 'Savings' }],
    'GET budget/2026-12': {
      unassigned: 0,
      canAssign: 0,
      envelopes: [
        { id: 'e1', name: 'Groceries', isArchived: false },
        { id: 'e2', name: 'Old', isArchived: true },
      ],
    },
  };

  /** The same answers when Groceries holds this many cents. */
  function withLeft(left: number) {
    const envelopes = [
      { id: 'e1', name: 'Groceries', left, isArchived: false },
    ];

    return { ...answers, 'GET budget/2026-12': { envelopes } };
  }

  function had(...descriptions: string[]) {
    return descriptions.map((description, index) => ({
      id: description + String(index),
      kind: description === 'Fees' ? 'Correction' : 'Spending',
      date: '2026-12-05',
      amount: 1250,
      description,
      accountId: 'a2',
      envelopeId: 'e1',
    }));
  }

  it('Given entries from two months, When adding, Then the latest names are offered once each', async () => {
    // Given
    serve({
      ...answers,
      'GET entries/2026-12': had('Bus', '', 'Milk', 'Fees', 'Bus'),
      'GET entries/2026-11': had('Milk', 'Rent', 'Gym', 'Film', 'Gas', 'Tea'),
    });

    // When
    open('add');

    // Then
    expect(await rows()).toEqual(['Bus', 'Milk', 'Rent', 'Gym', 'Film', 'Gas']);
  });

  it('Given an entry from last month, When its name is chosen, Then the form starts from it with today’s date', async () => {
    // Given
    const [rent] = had('Rent');
    serve({
      ...answers,
      'GET entries/2026-11': [{ ...rent, date: '2026-11-30' }],
    });
    open('add');

    // When
    fireEvent.click(await screen.findByRole('link', { name: 'Rent' }));
    await screen.findByText('Add it again');
    await screen.findByLabelText('Amount');

    // Then
    expect(
      [...document.querySelectorAll('form input, form select')].map(
        (field) => (field as HTMLInputElement).value,
      ),
    ).toEqual(['12.50', 'e1', 'a2', '2026-12-24', 'Rent']);
  });

  it('Given nothing was recorded, When adding, Then no names are offered', async () => {
    // Given
    serve(answers);

    // When
    open('add');
    await screen.findByLabelText('Amount');

    // Then
    expect(screen.queryByText(/had before/)).not.toBeInTheDocument();
  });

  it('Given spending, When saved, Then the envelope, account, amount and date are sent', async () => {
    // Given
    const sent = serve(answers);
    open('add');

    // When
    await fill('Amount', '25.50');
    await fill('Envelope', 'e1');
    await fill('Description (optional)', 'Milk');
    await press('Save');

    // Then
    expect(await saved(sent)).toEqual([
      {
        method: 'POST',
        path: 'entries/spending',
        body: {
          amount: 2550,
          date: '2026-12-24',
          description: 'Milk',
          accountId: 'a1',
          envelopeId: 'e1',
        },
      },
    ]);
  });

  it('Given income, When saved, Then no envelope is sent', async () => {
    // Given
    const sent = serve(answers);
    open('add');

    // When
    fireEvent.click(await screen.findByLabelText('Income'));
    await fill('Amount', '2000');
    await fill('Account', 'a2');
    await press('Save');

    // Then
    expect(await saved(sent)).toEqual([
      {
        method: 'POST',
        path: 'entries/income',
        body: {
          amount: 200000,
          date: '2026-12-24',
          description: '',
          accountId: 'a2',
        },
      },
    ]);
  });

  it('Given a refund, When saved, Then it goes back to its envelope', async () => {
    // Given
    const sent = serve(answers);
    open('add');

    // When
    fireEvent.click(await screen.findByLabelText('Refund'));
    await fill('Amount', '3');
    await fill('Envelope', 'e1');
    await press('Save');

    // Then
    expect((await saved(sent))[0]).toMatchObject({
      path: 'entries/refund',
      body: { accountId: 'a1', envelopeId: 'e1' },
    });
  });

  it('Given a transfer, When saved, Then both accounts are sent', async () => {
    // Given
    const sent = serve(answers);
    open('add');

    // When
    fireEvent.click(await screen.findByLabelText('Transfer'));
    await fill('Amount', '30');
    await fill('To account', 'a2');
    await press('Save');

    // Then
    expect(await saved(sent)).toEqual([
      {
        method: 'POST',
        path: 'entries/transfer',
        body: {
          amount: 3000,
          date: '2026-12-24',
          description: '',
          fromAccountId: 'a1',
          toAccountId: 'a2',
        },
      },
    ]);
  });

  it('Given an envelope, When it is chosen, Then it says what it has left', async () => {
    // Given
    serve(withLeft(13530));
    open('add');

    // When
    await fill('Envelope', 'e1');

    // Then
    expect(screen.getByText(/^Groceries has/)).toHaveTextContent(
      'Groceries has $135.30 left',
    );
  });

  it('Given an envelope with nothing left, When more is spent, Then it says what is overspent now', async () => {
    // Given
    serve(withLeft(0));
    open('add');
    await fill('Amount', '2.60');
    await fill('Envelope', 'e1');
    await screen.findByText('Groceries has $0.00 left');
    serve(withLeft(-260));

    // When
    await press('Save');

    // Then
    expect(await screen.findByText(/is overspent/)).toHaveTextContent(
      'Groceries is overspent by $2.60',
    );
  });

  it('Given a chosen envelope, When it turns out to be income and then spending after all, Then no envelope is chosen or named', async () => {
    // Given
    serve(withLeft(13530));
    open('add');
    await fill('Envelope', 'e1');

    // When
    fireEvent.click(screen.getByLabelText('Income'));
    fireEvent.click(screen.getByLabelText('Spending'));

    // Then
    expect([
      screen.getByLabelText<HTMLSelectElement>('Envelope').value,
      screen.queryByText(/^Groceries has/),
    ]).toEqual(['', null]);
  });

  it('Given an entry like before, When it is added again, Then its envelope says what it has left', async () => {
    // Given
    const [milk] = had('Milk');
    serve({ ...withLeft(13530), 'GET entries/2026-12': [milk] });

    // When
    open('again/2026-12/Milk0');

    // Then
    expect(await screen.findByText(/^Groceries has/)).toHaveTextContent(
      'Groceries has $135.30 left',
    );
  });

  it('Given an entry, When it has been saved, Then the form is empty and says so', async () => {
    // Given
    serve(answers);
    open('add');
    await fill('Amount', '25.50');
    await fill('Envelope', 'e1');

    // When
    await press('Save');
    const status = await screen.findByRole('status');

    // Then
    expect([
      status.textContent,
      screen.getByLabelText<HTMLInputElement>('Amount').value,
    ]).toEqual(['Saved.', '']);
  });

  it('Given the server refuses an entry, When saved, Then what was typed stays', async () => {
    // Given
    serve({ ...answers, 'POST entries/spending': refusal(422, 'No.') });
    open('add');
    await fill('Amount', '25.50');
    await fill('Envelope', 'e1');

    // When
    await press('Save');
    const reason = await screen.findByRole('alert');

    // Then
    expect([
      reason.textContent,
      screen.getByLabelText<HTMLInputElement>('Amount').value,
      screen.queryByRole('status'),
    ]).toEqual(['No.', '25.50', null]);
  });

  it('Given an archived envelope, When choosing one, Then only those in use are offered', async () => {
    // Given
    serve(answers);

    // When
    open('add');
    const envelopes = await screen.findByLabelText('Envelope');

    // Then
    expect(
      [...envelopes.querySelectorAll('option')].map(
        ({ textContent, disabled }) => [textContent, disabled],
      ),
    ).toEqual([
      ['Choose an envelope', true],
      ['Groceries', false],
    ]);
  });

  it('Given no accounts, When adding, Then the app asks for an account first', async () => {
    // Given
    serve({ 'GET accounts': [] });

    // When
    open('add');

    // Then
    expect(
      await screen.findByRole('link', { name: 'Add an account first' }),
    ).toHaveAttribute('href', '#/accounts');
  });
});

describe('activity', () => {
  const findLabel = 'A description, envelope, account or amount';
  const found = (count: number) =>
    Array.from({ length: count }, (_, index) => ({
      ...spending,
      id: String(index),
    }));
  const spending = {
    id: 'x1',
    kind: 'Spending',
    date: '2026-12-05',
    amount: 2550,
    description: 'Milk',
    account: 'Everyday',
    toAccount: null,
    envelope: 'Groceries',
    accountId: 'a1',
    toAccountId: null,
    envelopeId: 'e1',
  };

  it('Given each kind of entry, When listed, Then each shows what, how much, when and where', async () => {
    // Given
    serve({
      'GET entries/2026-12': [
        spending,
        {
          ...spending,
          id: 'x2',
          kind: 'Transfer',
          description: '',
          toAccount: 'Savings',
          envelope: null,
        },
        { ...spending, id: 'x3', kind: 'Income', envelope: null },
      ],
    });

    // When
    open('activity/2026-12');
    await screen.findAllByRole('listitem');

    // Then
    expect(
      [...document.querySelectorAll('summary')].map((row) => row.textContent),
    ).toEqual([
      'Milk-$25.50Sat, 5 Dec · Groceries · Everyday',
      'Transfer$25.50Sat, 5 Dec · Everyday → Savings',
      'Milk$25.50Sat, 5 Dec · Everyday',
    ]);
  });

  it('Given a mistake, When fixed, Then the form starts as it was and the right entry replaces it', async () => {
    // Given
    const sent = serve({
      'GET entries/2026-12': [spending],
      'GET accounts': [{ ...everyday, id: 'a0', name: 'Cash' }, everyday],
      'GET budget/2026-12': {
        envelopes: [
          { id: 'e0', name: 'Fun' },
          { id: 'e1', name: 'Groceries' },
        ],
      },
    });
    open('activity/2026-12');
    fireEvent.click(await screen.findByText('Fix this entry'));

    // When
    await fill('Amount', '26.50');
    await press('Save');

    // Then
    expect(await saved(sent)).toEqual([
      {
        method: 'POST',
        path: 'entries/spending',
        body: {
          replaces: 'x1',
          amount: 2650,
          date: '2026-12-05',
          description: 'Milk',
          accountId: 'a1',
          envelopeId: 'e1',
        },
      },
    ]);
  });

  it('Given a bill from another month, When it is added again, Then only the date is new', async () => {
    // Given
    const sent = serve({
      'GET entries/2026-11': [{ ...spending, date: '2026-11-05' }],
      'GET accounts': [{ ...everyday, id: 'a0', name: 'Cash' }, everyday],
      'GET budget/2026-12': {
        envelopes: [
          { id: 'e0', name: 'Fun' },
          { id: 'e1', name: 'Groceries' },
        ],
      },
    });
    open('activity/2026-11');
    fireEvent.click(await screen.findByText('Add it again with another date'));

    // When
    await press('Save');

    // Then
    expect(await saved(sent)).toEqual([
      {
        method: 'POST',
        path: 'entries/spending',
        body: {
          amount: 2550,
          date: '2026-12-24',
          description: 'Milk',
          accountId: 'a1',
          envelopeId: 'e1',
        },
      },
    ]);
  });

  it('Given an entry whose account and envelope are gone, When it is added again, Then neither is guessed', async () => {
    // Given
    serve({
      'GET entries/2026-12': [spending],
      'GET accounts': [{ ...everyday, id: 'a0', name: 'Cash' }],
      'GET budget/2026-12': { envelopes: [{ id: 'e0', name: 'Fun' }] },
    });

    // When
    open('again/2026-12/x1');
    await screen.findByLabelText('Account');

    // Then
    expect(
      [...document.querySelectorAll('select')].map((choice) => choice.value),
    ).toEqual(['', '']);
  });

  it('Given an entry somebody else undid, When it is opened to fix, Then the app says so', async () => {
    // Given
    serve({ 'GET entries/2026-12': [] });

    // When
    open('fix/2026-12/x1');

    // Then
    expect(
      await screen.findByText('This entry was already undone or replaced.'),
    ).toBeInTheDocument();
  });

  it('Given entries from any month, When some text is looked for, Then the ones the server finds show', async () => {
    // Given
    serve({
      'GET entries/2026-12': [],
      'GET entries/find?text=milk%20%26%20tea%2F': [
        { ...spending, date: '2025-12-05' },
      ],
    });
    open('activity');
    fireEvent.click(await screen.findByText('Find an entry from any month'));

    // When
    await fill(findLabel, 'milk & tea/');
    await press('Find');
    await screen.findByRole('listitem');

    // Then
    expect(document.querySelector('summary')).toHaveTextContent(
      'Milk-$25.50Fri, 5 Dec 2025 · Groceries · Everyday',
    );
  });

  it('Given something that was looked for, When the page opens again, Then the box still has it', async () => {
    // Given
    serve({ 'GET entries/find?text=50%25': [] });

    // When
    open('find/50%25');

    // Then
    expect(await screen.findByLabelText(findLabel)).toHaveValue('50%');
  });

  it('Given nothing found, When it is looked for, Then the page says so', async () => {
    // Given
    serve({ 'GET entries/find?text=yacht': [] });

    // When
    open('find/yacht');

    // Then
    expect(
      await screen.findByText('Nothing has “yacht” in it.'),
    ).toBeInTheDocument();
  });

  it('Given spending, a refund and other money that was found, When they show, Then the page says what the spending came to after refunds', async () => {
    // Given
    serve({
      'GET entries/find?text=milk': [
        { ...spending, id: 'a', amount: 2550 },
        { ...spending, id: 'b', amount: 1000 },
        { ...spending, id: 'c', kind: 'Refund', amount: 300 },
        { ...spending, id: 'd', kind: 'Income', amount: 5000 },
        { ...spending, id: 'e', kind: 'Transfer', amount: 7000 },
      ],
    });

    // When
    open('find/milk');

    // Then
    expect(
      await screen.findByText('You spent $32.50 on these.'),
    ).toBeInTheDocument();
  });

  it('Given only money that came in, When it is found, Then the page says nothing about spending', async () => {
    // Given
    serve({ 'GET entries/find?text=pay': [{ ...spending, kind: 'Income' }] });

    // When
    open('find/pay');
    await screen.findByRole('listitem');

    // Then
    expect(screen.queryByText(/You spent/)).not.toBeInTheDocument();
  });

  it('Given as many entries as the server sends, When they show, Then a note says that there may be more', async () => {
    // Given
    serve({ 'GET entries/find?text=milk': found(100) });

    // When
    open('find/milk');
    await screen.findAllByText('Milk');

    // Then
    expect(screen.queryByText('Only the newest 100 show.')).toBeInTheDocument();
  });

  it('Given one entry fewer than the server can send, When they show, Then there is no such note', async () => {
    // Given
    serve({ 'GET entries/find?text=milk': found(99) });

    // When
    open('find/milk');
    await screen.findAllByText('Milk');

    // Then
    expect(
      screen.queryByText('Only the newest 100 show.'),
    ).not.toBeInTheDocument();
  });

  it('Given only spaces, When they are looked for, Then the box is empty again', async () => {
    // Given
    serve({ 'GET entries/find?text=%20': [spending] });
    open('find');

    // When
    await fill(findLabel, ' ');
    await press('Find');
    await vi.waitUntil(() => window.location.hash !== '#/find');

    // Then
    expect(await screen.findByLabelText(findLabel)).toHaveValue('');
  });

  it('Given an address that somebody broke, When it is opened, Then the box has what can be read', async () => {
    // Given
    serve({ 'GET entries/find?text=50%25': [] });

    // When
    open('find/50%');

    // Then
    expect(await screen.findByLabelText(findLabel)).toHaveValue('50%');
  });

  it('Given a mistake, When undone, Then that entry is sent', async () => {
    // Given
    const sent = serve({ 'GET entries/2026-12': [spending] });
    open('activity/2026-12');

    // When
    fireEvent.click(await screen.findByText('Undo this entry'));

    // Then
    expect(await saved(sent)).toEqual([
      { method: 'POST', path: 'entries/x1/undo', body: {} },
    ]);
  });
});
