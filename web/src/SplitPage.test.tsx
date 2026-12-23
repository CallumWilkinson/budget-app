import { screen } from '@testing-library/react';
import { fill, open, press, saved, serve } from './test-setup';

describe('splitting a purchase', () => {
  const answers = {
    'GET accounts': [
      { id: 'a1', name: 'Everyday', openedOn: '2026-01-01', balance: 0 },
    ],
    'GET budget/2026-12': {
      envelopes: [
        { id: 'e1', name: 'Food', isArchived: false },
        { id: 'e2', name: 'Home', isArchived: false },
        { id: 'e3', name: 'Old', isArchived: true },
      ],
    },
  };

  it('Given two envelopes, When one pays a part, Then the other pays the rest', async () => {
    // Given
    const sent = serve(answers);
    open('split');

    // When
    await fill('Total price', '80');
    await fill('Envelope', 'e1');
    await fill('Pays', '50.25');
    await fill('Envelope that pays the rest', 'e2');
    await fill('Description (optional)', 'Shop');
    await press('Save');

    // Then
    expect(await saved(sent)).toEqual([
      {
        method: 'POST',
        path: 'entries/split',
        body: {
          accountId: 'a1',
          date: '2026-12-24',
          description: 'Shop',
          parts: [
            { envelopeId: 'e1', amount: 5025 },
            { envelopeId: 'e2', amount: 2975 },
          ],
        },
      },
    ]);
  });

  it('Given a purchase, When parts are added, Then there can be twenty with the rest', async () => {
    // Given
    serve(answers);
    open('split');

    // When
    for (let count = 1; count < 19; count++) {
      await press('Add another part');
    }

    // Then
    expect([
      screen.getAllByRole('group', { name: /^Part/ }).length,
      screen.queryByText('Add another part'),
    ]).toEqual([19, null]);
  });

  it('Given one part too many, When the last is removed, Then only the first is left', async () => {
    // Given
    serve(answers);
    open('split');
    await press('Add another part');

    // When
    await press('Remove the last part');

    // Then
    expect([
      screen.getAllByRole('group', { name: /^Part/ }).length,
      screen.queryByText('Remove the last part'),
    ]).toEqual([1, null]);
  });

  it('Given no accounts, When the page opens, Then it leads to adding one', async () => {
    // Given
    serve({ ...answers, 'GET accounts': [] });

    // When
    open('split');

    // Then
    expect(await screen.findByText('Add an account first')).toHaveAttribute(
      'href',
      '#/accounts',
    );
  });

  it('Given parts that leave nothing, When saved, Then nothing is sent and it says why', async () => {
    // Given
    const sent = serve(answers);
    open('split');
    await fill('Total price', '50');
    await fill('Envelope', 'e1');
    await fill('Pays', '50');
    await fill('Envelope that pays the rest', 'e2');

    // When
    await press('Save');
    const alert = await screen.findByRole('alert');

    // Then
    expect([alert.textContent, sent]).toEqual([
      'Nothing is left for the last envelope to pay.',
      [],
    ]);
  });

  it('Given an archived envelope, When a purchase is split, Then it can’t be chosen', async () => {
    // Given
    serve(answers);

    // When
    open('split');

    // Then
    expect(
      [
        ...(await screen.findByLabelText('Envelope that pays the rest'))
          .children,
      ].map((option) => option.textContent),
    ).toEqual(['Choose an envelope', 'Food', 'Home']);
  });

  it('Given the Add page, When it opens, Then it leads to splitting a purchase', async () => {
    // Given
    serve(answers);

    // When
    open('add');

    // Then
    expect(await screen.findByText(/^Split a/)).toHaveAttribute(
      'href',
      '#/split',
    );
  });
});
