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
