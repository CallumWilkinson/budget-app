import { useState } from 'react';
import { addMonths, monthName, thisMonth } from './dates';
import { Field } from './Field';
import { formatMoney, payOff } from './money';

/** Works out, while somebody types, when a card or loan will be paid back. Nothing is saved. */
export function PayOff({ owed }: { owed: number }) {
  // Not a number while a field is blank or can't be read, and then there is no answer yet.
  const [dollars, setDollars] = useState(NaN);
  const [percent, setPercent] = useState(NaN);
  const eachMonth = Math.round(dollars * 100);

  return (
    <section className="card">
      <h2>When will it be paid off?</h2>
      <Field
        label="Paid each month ($)"
        type="number"
        min="0"
        step="0.01"
        inputMode="decimal"
        onChange={(event) => {
          setDollars(event.target.valueAsNumber);
        }}
      />
      <Field
        label="Interest a year (%), or 0 for none"
        type="number"
        min="0"
        step="0.01"
        inputMode="decimal"
        onChange={(event) => {
          setPercent(event.target.valueAsNumber);
        }}
      />
      <p role="status">
        {eachMonth > 0 && percent >= 0 && answer(owed, eachMonth, percent)}
      </p>
    </section>
  );
}

function answer(owed: number, eachMonth: number, percent: number): string {
  const result = payOff(owed, eachMonth, percent);

  if (!result) {
    return 'That takes more than 50 years. Try paying more each month.';
  }

  const { months, interest } = result;
  const last = monthName(addMonths(thisMonth(), months));

  return `Paid off in ${String(months)} ${months === 1 ? 'month' : 'months'}, in ${last}, if you buy nothing else with it. The interest comes to ${formatMoney(interest)}.`;
}
