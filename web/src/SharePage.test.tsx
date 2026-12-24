import { screen } from '@testing-library/react';
import { fill, open, press, refusal, rows, saved, serve } from './test-setup';

const answers = {
  'GET household/people': ['callum@example.com', 'sam@example.com'],
  'POST household/invite': { invite: 'SEALED' },
};

const link = `${window.location.origin}/#/join/SEALED`;

describe('sharing a budget', () => {
  it('Given two people share a budget, When the page opens, Then both are listed', async () => {
    // Given
    serve(answers);

    // When
    open('share');

    // Then
    expect(await rows()).toEqual(['callum@example.com', 'sam@example.com']);
  });

  it('Given no link yet, When one is made, Then it shows and nothing says it was copied', async () => {
    // Given
    serve(answers);
    open('share');

    // When
    await press('Make an invite link');
    const field = await screen.findByLabelText<HTMLInputElement>('Invite link');

    // Then
    expect([field.value, screen.queryByRole('status')]).toEqual([link, null]);
  });

  it('Given a link, When it is copied, Then it is ready to paste', async () => {
    // Given
    const writeText = vi.fn(() => Promise.resolve());
    vi.stubGlobal('navigator', { clipboard: { writeText } });
    serve(answers);
    open('share');
    await press('Make an invite link');

    // When
    await press('Copy the link');
    await screen.findByText('Copied. Send it to them.');

    // Then
    expect(writeText).toHaveBeenCalledWith(link);
  });

  it('Given an invite, When somebody new opens it, Then it says what it is for', async () => {
    // Given
    serve({ 'GET auth/me': refusal(401) });

    // When
    open('join/SEALED');

    // Then
    expect(
      await screen.findByText(
        'You’re invited to share a budget. Create an account to join it.',
      ),
    ).toBeInTheDocument();
  });

  it('Given the sign-in page is already open, When an invite is opened there, Then it asks for a new account', async () => {
    // Given
    serve({ 'GET auth/me': refusal(401) });
    open();
    await screen.findByLabelText('Password');

    // When
    window.location.hash = '#/join/SEALED';

    // Then
    expect(
      await screen.findByRole('button', { name: 'Create account' }),
    ).toBeInTheDocument();
  });

  it('Given an invite, When somebody new creates an account, Then the invite is sent with it', async () => {
    // Given
    const sent = serve({ 'GET auth/me': refusal(401) });
    open('join/SEALED');

    // When
    await fill('Email', 'sam@example.com');
    await fill('Password (at least 12 characters)', 'correct horse battery');
    await press('Create account');

    // Then
    expect((await saved(sent))[0]).toEqual({
      method: 'POST',
      path: 'auth/register',
      body: {
        email: 'sam@example.com',
        password: 'correct horse battery',
        invite: 'SEALED',
      },
    });
  });

  it('Given an invite, When it has been used, Then the budget opens', async () => {
    // Given
    serve({ 'GET auth/me': refusal(401) });
    open('join/SEALED');
    await fill('Email', 'sam@example.com');
    await fill('Password (at least 12 characters)', 'correct horse battery');
    serve({ 'GET accounts': [] });

    // When
    await press('Create account');

    // Then
    expect(
      await screen.findByText('Start with a bank file'),
    ).toBeInTheDocument();
  });

  it('Given an invite, When somebody with an account signs in from it, Then their budget opens', async () => {
    // Given
    serve({ 'GET auth/me': refusal(401) });
    open('join/SEALED');
    await press('I already have an account');
    await fill('Email', 'sam@example.com');
    await fill('Password', 'correct horse battery');
    serve({ 'GET accounts': [] });

    // When
    await press('Sign in');

    // Then
    expect(
      await screen.findByText('Start with a bank file'),
    ).toBeInTheDocument();
  });

  it('Given an invite, When the server is slow to say who joined, Then the page doesn’t change to an empty form', async () => {
    // Given
    serve({ 'GET auth/me': refusal(401) });
    open('join/SEALED');
    await fill('Email', 'sam@example.com');
    await fill('Password (at least 12 characters)', 'correct horse battery');
    const sent = serve({ 'GET auth/me': new Promise(() => undefined) });

    // When
    await press('Create account');
    await saved(sent);
    await new Promise((resolve) => setTimeout(resolve, 50));

    // Then
    expect(window.location.hash).toBe('#/join/SEALED');
  });

  it('Given an invite, When somebody already signed in opens it, Then it says how to use it', async () => {
    // Given
    serve({});

    // When
    open('join/SEALED');

    // Then
    expect(
      await screen.findByText(/^This invite is for somebody new/),
    ).toBeInTheDocument();
  });
});
