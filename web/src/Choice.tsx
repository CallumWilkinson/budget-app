interface Props {
  label: string;
  name: string;
  options: { id: string; name: string }[];
  /** Shown first and can't be chosen, so that nobody picks the wrong one by accident. */
  prompt?: string;
}

export function Choice({ label, name, options, prompt }: Props) {
  return (
    <label>
      {label}
      <select name={name} required defaultValue={prompt && ''}>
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
