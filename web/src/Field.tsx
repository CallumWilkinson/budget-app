import type { ComponentProps } from 'react';

interface Props extends ComponentProps<'input'> {
  label: string;
}

export function Field({ label, ...input }: Props) {
  return (
    <label>
      {label}
      <input required {...input} />
    </label>
  );
}

/** An account's balance. Phone number pads have no minus key, so owing money is a choice. */
export function BalanceFields({ owes = false }: { owes?: boolean }) {
  return (
    <>
      <label>
        This account
        <select name="owes" defaultValue={owes ? 'yes' : 'no'}>
          <option value="no">holds money</option>
          <option value="yes">owes money, like a credit card</option>
        </select>
      </label>
      <MoneyField label="How much" />
    </>
  );
}

export function MoneyField({ label }: { label: string }) {
  return (
    <Field
      label={label}
      name="amount"
      inputMode="decimal"
      autoComplete="off"
      placeholder="0.00"
    />
  );
}
