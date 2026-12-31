/** Whether the app runs without a server, with the budget kept in this browser. */
export function isBrowserEdition(): boolean {
  return import.meta.env.MODE === 'browser';
}

/** Whether the browser edition runs inside the Windows app, which keeps the budget in a file (see windowsFile.ts). */
export function isWindowsApp(): boolean {
  return (
    (window as { chrome?: { webview?: unknown } }).chrome?.webview !== undefined
  );
}
