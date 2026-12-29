import {
  useIsMutating,
  useMutation,
  useQueryClient,
} from '@tanstack/react-query';
import type { ReactNode } from 'react';

interface Props {
  button: string;
  done?: string;
  /** Looks like a link, for a page where something else matters more. */
  isQuiet?: boolean;
  action: (read: (field: string) => string) => Promise<void>;
  children?: ReactNode;
}

/** A form that does one thing, then refreshes everything on screen, or says why it was refused. */
export function ActionForm({ button, done, isQuiet, action, children }: Props) {
  const queries = useQueryClient();
  // Any form's, because signing out while a new password is on its way would sign you back in.
  const isBusy = useIsMutating() > 0;
  const { mutate, isSuccess, error } = useMutation({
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
        if (queries.isMutating() === 0) {
          mutate(event.currentTarget);
        }
      }}
    >
      <fieldset disabled={isBusy}>{children}</fieldset>
      {error && <p role="alert">{error.message}</p>}
      {done && isSuccess && <p role="status">{done}</p>}
      <button
        type="submit"
        className={isQuiet ? 'link' : undefined}
        disabled={isBusy}
      >
        {button}
      </button>
    </form>
  );
}
