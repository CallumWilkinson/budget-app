/** Whether the app runs without a server, with the budget kept in this browser. */
export function isBrowserEdition(): boolean {
  return import.meta.env.MODE === 'browser';
}

/** Whether the browser edition runs inside the Windows app, which keeps the budget in a file (see windowsFile.ts). */
export function isWindowsApp(): boolean {
  // The name that src/BudgetLedger.Windows/AppWindow.cs gives the pages. No website can have it.
  return window.location.hostname === 'budget-ledger.example';
}
