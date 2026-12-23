import { screen } from '@testing-library/react';
import { open, press, saved, serve } from './test-setup';

describe('things put away', () => {
  const putAway = {
    accounts: [{ id: 'a1', name: 'Old card' }],
    envelopes: [{ id: 'e1', name: 'Wedding' }],
  };

  it('Given a closed account and an archived envelope, When the page opens, Then both can be brought back', async () => {
    // Given
    serve({ 'GET put-away': putAway });

    // When
    open('put-away');
    await screen.findByText('Wedding');

    // Then
    expect(
      screen
        .getAllByRole('heading', { level: 2 })
        .map((heading) => heading.parentElement?.textContent),
    ).toEqual([
      'EnvelopesWeddingBring back Wedding',
      'AccountsOld cardBring back Old card',
    ]);
  });

  it('Given an archived envelope, When it is brought back, Then that is sent', async () => {
    // Given
    const sent = serve({ 'GET put-away': putAway });
    open('put-away');

    // When
    await press('Bring back Wedding');

    // Then
    expect((await saved(sent)).map((each) => each.path)).toEqual([
      'envelopes/e1/restore',
    ]);
  });

  it('Given a closed account, When it is brought back, Then that is sent', async () => {
    // Given
    const sent = serve({ 'GET put-away': putAway });
    open('put-away');

    // When
    await press('Bring back Old card');

    // Then
    expect((await saved(sent)).map((each) => each.path)).toEqual([
      'accounts/a1/reopen',
    ]);
  });

  it('Given nothing put away, When the page opens, Then it says what is kept here', async () => {
    // Given
    serve({ 'GET put-away': { accounts: [], envelopes: [] } });

    // When
    open('put-away');

    // Then
    expect(await screen.findByText(/^Nothing is put away/)).toBeInTheDocument();
  });

  it('Given only a closed account, When the page opens, Then envelopes aren’t mentioned', async () => {
    // Given
    serve({ 'GET put-away': { ...putAway, envelopes: [] } });

    // When
    open('put-away');
    await screen.findByText('Old card');

    // Then
    expect(screen.queryByText('Envelopes')).toBeNull();
  });
});
