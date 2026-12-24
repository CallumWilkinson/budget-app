interface Props {
  label: string;
  name: string;
  options: { id: string; name: string }[];
  /** Shown first and can't be chosen, so that nobody picks the wrong one by accident. */
  prompt?: string;
  /** The ID of the option to start on. */
  chosen?: string | null;
}

export function Choice({ label, name, options, prompt, chosen }: Props) {
  return (
    <label>
      {label}
      <select name={name} required defaultValue={chosen ?? (prompt && '')}>
        {prompt && (
          <option value="" disabled>
            {prompt}
          </option>
        )}
        {options.map((option) => (
          <option key={option.id} value={option.id}>
            {option.name}
          </option>
        ))}
      </select>
    </label>
  );
}
