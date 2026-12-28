/** Whether the app runs without a server, with the budget kept in this browser. */
export function isBrowserEdition(): boolean {
  return import.meta.env.MODE === 'browser';
}
