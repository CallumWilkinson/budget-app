import { formatDollars, formatMoney, parseCents, payOff } from './money';

describe('money', () => {
  it('Given amounts in cents, When formatted, Then they read as Australian dollars', () => {
    // Given
    const cents = [123456, 0, -5];

    // When
    const formatted = cents.map(formatMoney);

    // Then
    expect(formatted).toEqual(['$1,234.56', '$0.00', '-$0.05']);
  });

  it('Given amounts for a chart, When formatted, Then they are whole dollars and short', () => {
    // Given
    const cents = [123456, 9999949, 12345600, -500];

    // When
    const formatted = cents.map(formatDollars);

    // Then
    expect(formatted).toEqual(['$1,235', '$99,999', '$123K', '-$5']);
  });

  it('Given the ways people type amounts, When read, Then each becomes exact cents', () => {
    // Given
    const typed = [
      '12.50',
      '12.5',
      ' $1,234.56 ',
      '7',
      '.05',
      '-3.10',
      '-$3',
      '1,234,567',
      '1.15',
      '9999999999.99',
    ];

    // When
    const cents = typed.map(parseCents);

    // Then
    expect(cents).toEqual([
      1250, 1250, 123456, 700, 5, -310, -300, 123456700, 115, 999999999999,
    ]);
  });

  it('Given text that is not a clear amount, When read, Then it is refused', async () => {
    // Given
    const typed = [
      '',
      '-',
      '$',
      'abc',
      '12,50',
      '1,23',
      '1234,567',
      '1.234',
      '1.',
      '1e5',
      '1 2',
      '12345678901',
    ];

    // When
    const results = await Promise.allSettled(
      typed.map((text) => Promise.resolve(text).then(parseCents)),
    );

    // Then
    expect(new Set(results.map(({ status }) => status))).toEqual(
      new Set(['rejected']),
    );
  });

  it('Given $1,000 owed at 12% a year, When $500 is paid each month, Then interest is added before each payment', () => {
    // Given
    const owed = 100000;

    // When
    const result = payOff(owed, 50000, 12);

    // Then
    expect(result).toEqual({ months: 3, interest: 1000 + 510 + 15 });
  });

  it('Given nothing left after the last payment, When it is worked out, Then no further month is needed', () => {
    // Given
    const owed = 60000;

    // When
    const results = [payOff(owed, 100, 0), payOff(owed, 99, 0)];

    // Then
    expect(results).toEqual([{ months: 600, interest: 0 }, null]);
  });

  it('Given interest that is more than the payment, When it is worked out, Then it never ends', () => {
    // Given
    const owed = 100000;

    // When
    const result = payOff(owed, 999, 12);

    // Then
    expect(result).toBeNull();
  });

  it('Given a mistyped amount, When read, Then the message shows a good one', () => {
    // Given
    const typed = '12,50';

    // When
    const read = () => parseCents(typed);

    // Then
    expect(read).toThrow('Enter an amount such as 12.50.');
  });
});
