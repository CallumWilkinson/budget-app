import { useMutation } from '@tanstack/react-query';
import type { ReactNode } from 'react';
import { getFile } from './api';
import { download } from './download';
import { isBrowserEdition } from './edition';

interface Props {
  path: string;
  name: string;
  /** Saves the server's file, instead of letting the phone open it. */
  download?: boolean;
  className?: string;
  children: ReactNode;
}

/** A link to a file that the server makes. Without a server, a button makes the same file here. */
export function FileLink(props: Props) {
  return isBrowserEdition() ? (
    <FileButton {...props} />
  ) : (
    <a
      className={props.className}
      href={`/api/${props.path}`}
      download={props.download}
    >
      {props.children}
    </a>
  );
}

function FileButton({ path, name, className = 'link', children }: Props) {
  const { mutate, error } = useMutation({
    mutationFn: async () => {
      const { type, text } = await getFile(path);
      download(name, type, text);
    },
  });

  return (
    <>
      {error && <p role="alert">{error.message}</p>}
      <button
        type="button"
        className={className}
        onClick={() => {
          mutate();
        }}
      >
        {children}
      </button>
    </>
  );
}
