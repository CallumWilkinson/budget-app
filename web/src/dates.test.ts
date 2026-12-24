import {
  addMonths,
  dayName,
  lastDay,
  monthName,
  thisMonth,
  today,
} from './dates';

describe('dates', () => {
  it('Given morning in Melbourne on the first of a month, When asked for today, Then it is Melbourne’s date', () => {
    // Given
    vi.setSystemTime(new Date('2026-12-31T14:00:00Z'));

    // When
    const dates = [today(), thisMonth()];

    // Then
    expect(dates).toEqual(['2027-01-01', '2027-01']);
  });

  it('Given December, When a month is added and taken away, Then the year changes only when it should', () => {
    // Given
    const month = '2026-12';

    // When
    const months = [addMonths(month, 1), addMonths(month, -1)];

    // Then
    expect(months).toEqual(['2027-01', '2026-11']);
  });

  it('Given February in a leap year, When its last day is asked for, Then it is the 29th', () => {
    // Given
    const month = '2028-02';

    // When
    const day = lastDay(month);

    // Then
    expect(day).toBe('2028-02-29');
  });

  it('Given a month and a day, When named, Then they read naturally', () => {
    // Given
    const [month, day] = ['2026-12', '2026-12-05'];

    // When
    const names = [monthName(month), dayName(day)];

    // Then
    expect(names).toEqual(['December 2026', 'Sat, 5 Dec']);
  });

  it('Given a day in another year, When named, Then the year is there', () => {
    // Given
    const day = '2025-12-05';

    // When
    const name = dayName(day);

    // Then
    expect(name).toBe('Fri, 5 Dec 2025');
  });
});
