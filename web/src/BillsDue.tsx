import type { Bill } from './api';
import { addDays, dayName, today } from './dates';
import { Load } from './Load';

/** Reminds the person of bills that are due in the next week, or were due already. */
export function BillsDue() {
  return (
    <Load<Bill[]> path="bills">
      {(bills) => {
        const inAWeek = addDays(today(), 7);
        const soon = bills.filter((bill) => bill.due <= inAWeek);

        return (
          soon.length > 0 && (
            <p>
              <a href="#/bills">
                Due by {dayName(inAWeek)}:{' '}
                {soon.map((bill) => bill.name).join(', ')}
              </a>
            </p>
          )
        );
      }}
    </Load>
  );
}
