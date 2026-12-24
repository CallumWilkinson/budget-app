interface Props {
  label: string;
  name: string;
  options: { id: string; name: string }[];
  /** Shown first and can't be chosen, so that nobody picks the wrong one by accident. */
  prompt?: string;
  /** The ID of the option to start on, if it is still there. */
  chosen?: string | null;
  onChoose?: (id: string) => void;
}

export function Choice({
  label,
  name,
  options,
  prompt,
  chosen,
  onChoose,
}: Props) {
  const start = options.find((option) => option.id === chosen)?.id;

  return (
    <label>
      {label}
      <select
        name={name}
        required
        defaultValue={start ?? (prompt && '')}
        onChange={(event) => {
          onChoose?.(event.target.value);
        }}
      >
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
