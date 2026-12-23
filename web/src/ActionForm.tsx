import { useMutation, useQueryClient } from '@tanstack/react-query';
import { useId, type ReactNode } from 'react';

interface Props {
  button: string;
  done?: string;
  action: (read: (field: string) => string) => Promise<void>;
  children?: ReactNode;
}

/** A form that does one thing, then refreshes everything on screen, or says why it was refused. */
export function ActionForm({ button, done, action, children }: Props) {
  const queries = useQueryClient();
  const mutationKey = [useId()];
  const { mutate, isPending, isSuccess, error } = useMutation({
    mutationKey,
    mutationFn: async (form: HTMLFormElement) => {
      const fields = new FormData(form);
      await action((field) => fields.get(field) as string);
      form.reset();
    },
    // Even after a failure, because the server may have saved it before the connection dropped.
    onSettled: () => queries.invalidateQueries(),
  });

  return (
    <form
      onSubmit={(event) => {
        event.preventDefault();

        // A double tap can arrive before the button is disabled.
        if (queries.isMutating({ mutationKey }) === 0) {
          mutate(event.currentTarget);
        }
      }}
    >
      <fieldset disabled={isPending}>{children}</fieldset>
      {error && <p role="alert">{error.message}</p>}
      {done && isSuccess && <p role="status">{done}</p>}
      <button type="submit" disabled={isPending}>
        {button}
      </button>
    </form>
  );
}
