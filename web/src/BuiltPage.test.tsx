import { fireEvent, screen } from '@testing-library/react';
import { open, openBrowserEdition, press, serve } from './test-setup';

const checks = 'Automatic checks';
const reviewer = 'A second AI, reviewing it';
/** What moves on from each story, in order. */
const buttons = [
  ...Array<string>(4).fill('Next story'),
  'Back to the first story',
];
const verdict = /^(Yes|No, it was): /;

describe('how it was built', () => {
  it('Given a story, When nobody has guessed yet, Then it gives nothing away', async () => {
    // Given
    serve({});

    // When
    open('built');
    await screen.findByText(/everybody’s spending/);

    // Then
    expect([
      screen.queryByText(verdict),
      screen.queryByRole('link', { name: 'See it on GitHub' }),
    ]).toEqual([null, null]);
  });

  it('Given a wrong guess, When another is made, Then screen readers read out a whole new answer', async () => {
    // Given
    serve({});
    open('built');
    await press(reviewer);
    const spoken = screen.getByText(verdict).closest('[aria-live=polite]');
    const wrong = screen.getByText(verdict);

    // When
    await press(checks);

    // Then
    expect([
      spoken?.contains(screen.getByText(verdict)),
      wrong.isConnected,
    ]).toEqual([true, false]);
  });

  it('Given a story, When nobody has guessed yet, Then the place that screen readers read out is there already', async () => {
    // Given
    serve({});

    // When
    open('built');
    const story = await screen.findByText(/everybody’s spending/);

    // Then
    expect(story.closest('[aria-live=polite]')).toBeVisible();
  });

  it('Given a story, When the guess is right, Then it says so and shows where it happened', async () => {
    // Given
    serve({});
    open('built');

    // When
    await press(checks);

    // Then
    expect(result()).toEqual({
      verdict: 'Yes: Automatic checks',
      link: 'https://github.com/callumwilkinson/budget-app/pull/53',
    });
  });

  it('Given a story, When the guess is wrong, Then it says who it was', async () => {
    // Given
    serve({});
    open('built');

    // When
    await press(reviewer);

    // Then
    expect(result().verdict).toBe('No, it was: Automatic checks');
  });

  it('Given a guess, When the next story opens, Then it starts without one', async () => {
    // Given
    serve({});
    open('built');
    await press(checks);

    // When
    await press('Next story');
    await screen.findByText(/a goal of \$600/);

    // Then
    expect(screen.queryByText(verdict)).toBeNull();
  });

  it('Given all five stories, When the human reviewer is guessed for each, Then only the last one was', async () => {
    // Given
    serve({});
    open('built');
    const verdicts = [];

    // When
    for (const button of buttons) {
      await press('Human reviewer');
      verdicts.push(result());
      await press(button);
    }

    // Then
    expect(verdicts).toEqual([
      { verdict: 'No, it was: Automatic checks', link: pull(53) },
      { verdict: 'No, it was: A second AI, reviewing it', link: pull(73) },
      { verdict: 'No, it was: Automatic checks', link: pull(45) },
      { verdict: 'No, it was: A second AI, reviewing it', link: pull(50) },
      { verdict: 'Yes: Human reviewer', link: undefined },
    ]);
  });

  it('Given the first story, When the next one opens, Then it says which one it is', async () => {
    // Given
    serve({});
    open('built');

    // When
    await press('Next story');

    // Then
    expect(await screen.findByText('Story 2 of 5')).toBeVisible();
  });

  it('Given a story, When somebody guesses, Then only that answer is marked as chosen', async () => {
    // Given
    serve({});
    open('built');

    // When
    await press(reviewer);

    // Then
    expect(
      screen
        .getAllByRole('button', { pressed: true })
        .map((button) => button.textContent),
    ).toEqual([reviewer]);
  });

  it('Given this page, When a visitor wants to know how the app works, Then that page opens', async () => {
    // Given
    serve({});
    open('built');

    // When
    fireEvent.click(
      await screen.findByRole('link', { name: 'How this app works' }),
    );

    // Then
    expect(await screen.findByText('What the app saves')).toBeVisible();
  });

  it('Given the first page, When a visitor wants to know how it was built, Then that page opens', async () => {
    // Given
    serve({ 'GET budget/2026-12': { isExample: true } });
    openBrowserEdition();

    // When
    fireEvent.click(
      await screen.findByRole('link', {
        name: 'AI workflow used to build this app',
      }),
    );

    // Then
    expect(await screen.findByText('Guess who stopped it')).toBeVisible();
  });

  it('Given the More page, When a visitor wants to know how it was built, Then that page opens', async () => {
    // Given
    serve({});
    open('more');

    // When
    fireEvent.click(
      await screen.findByRole('link', {
        name: /^AI workflow used to build this app/,
      }),
    );

    // Then
    expect(await screen.findByText('Guess who stopped it')).toBeVisible();
  });

  it('Given the page on how the app works, When a visitor wants to know how it was built, Then that page opens', async () => {
    // Given
    serve({});
    open('how');

    // When
    fireEvent.click(
      await screen.findByRole('link', {
        name: 'AI workflow used to build this app',
      }),
    );

    // Then
    expect(await screen.findByText('Guess who stopped it')).toBeVisible();
  });

  it('Given example money, When a visitor wants to know how it was built, Then that page opens', async () => {
    // Given
    serve({
      'GET spending/2026-12': {
        income: 0,
        spent: 0,
        months: [],
        balances: [],
        envelopes: [],
      },
      'GET budget/2026-12': { isExample: true },
    });
    open('spending/2026-12');

    // When
    fireEvent.click(
      await screen.findByRole('link', {
        name: 'AI workflow used to build this app',
      }),
    );

    // Then
    expect(await screen.findByText('Guess who stopped it')).toBeVisible();
  });

  it('Given the last story, When the next one opens, Then it is the first again', async () => {
    // Given
    serve({});
    open('built');

    // When
    for (const button of buttons) {
      await press(button);
    }

    // Then
    expect(await screen.findByText(/everybody’s spending/)).toBeVisible();
  });
});

function pull(number: number): string {
  return `https://github.com/callumwilkinson/budget-app/pull/${String(number)}`;
}

/** What the page says about a guess. */
function result() {
  return {
    verdict: screen.getByText(verdict).textContent,
    link: screen
      .queryByRole<HTMLAnchorElement>('link', { name: 'See it on GitHub' })
      ?.getAttribute('href'),
  };
}
