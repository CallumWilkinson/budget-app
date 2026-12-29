import { useEffect, useState } from 'react';

/** The app's own files: the code, which the build puts in two folders, and the icons that browsers ask for themselves. */
const appFile =
  /^((assets\/index-[\w-]{8}|_framework\/[\w.]+)\.(js|css|wasm|dat)|favicon\.svg|icon-(180|192|512)\.png|manifest\.webmanifest)$/;

/** Stays on screen in the browser edition, so that anybody can see that using it sends nothing. */
export function SentCounter() {
  const [count, setCount] = useState(0);

  useEffect(() => {
    let sent = 0;
    const observer = new PerformanceObserver((list) => {
      sent += list
        .getEntries()
        .filter(({ name }) => !isPartOfTheApp(name)).length;
      setCount(sent);
    });
    // "buffered" also gives what was asked for before now.
    observer.observe({ type: 'resource', buffered: true });

    return () => {
      observer.disconnect();
    };
  }, []);

  return (
    <a className={count > 0 ? 'sent short' : 'sent'} href="#/private">
      Sent to the internet: {count}
    </a>
  );
}

function isPartOfTheApp(address: string): boolean {
  return appFile.test(address.replace(new URL('.', document.baseURI).href, ''));
}
