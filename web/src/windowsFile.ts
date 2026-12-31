import type { SavedEvents } from './savedEvents';

/** The Windows app's own part (src/BudgetLedger.Windows/BudgetFile.cs), which keeps the budget in one file. */
interface BudgetFile {
  Read: () => Promise<string>;
  Add: (lines: string) => Promise<void>;
  Replace: (lines: string) => Promise<void>;
}

interface WindowsApp {
  chrome: { webview: { hostObjects: { budgetFile: BudgetFile } } };
}

/** Uses the Windows app's file in place of the browser's database. */
export function windowsFile(): SavedEvents {
  const file = (window as unknown as WindowsApp).chrome.webview.hostObjects
    .budgetFile;
  const readAll = async () =>
    (await file.Read()).split('\n').filter((line) => line !== '');

  return {
    readAll,
    lastLine: async () => (await readAll()).at(-1) ?? null,
    add: (lines) => file.Add(asText(lines)),
    replaceAll: (lines) => file.Replace(asText(lines)),
  };
}

function asText(lines: string[]): string {
  return lines.map((line) => `${line}\n`).join('');
}
