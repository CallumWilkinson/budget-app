import type { RegularPayment } from './api';

type Kind = 'Bill' | 'Income' | 'Transfer';

export function kindOf(payment: RegularPayment): Kind {
  if (payment.envelopeId) {
    return 'Bill';
  }

  return payment.toAccountId ? 'Transfer' : 'Income';
}
