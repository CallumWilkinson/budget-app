import { useQuery } from '@tanstack/react-query';
import type { ReactNode } from 'react';
import { get } from './api';

interface Props<T> {
  path: string;
  children: (data: T) => ReactNode;
}

/** Fetches something from the server and shows it, or says that it is loading or why it can't. */
export function Load<T>({ path, children }: Props<T>) {
  const { data, error } = useQuery({
    queryKey: [path],
    queryFn: () => get<T>(path),
  });

  return (
    <>
      {error && <p role="alert">{error.message}</p>}
      {data !== undefined && children(data)}
      {data === undefined && !error && <p className="muted">Loading…</p>}
    </>
  );
}
