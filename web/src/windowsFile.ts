import type { SavedEvents } from './savedEvents';

/** The Windows app's own part (src/BudgetLedger.Windows/BudgetFile.cs), which keeps the budget in one file. */
interface BudgetFile {
  Read: () => Promise<string>;
  Add: (lines: string) => Promise<void>;
  Replace: (lines: string) => Promise<void>;
}

interface WindowsApp {
  chrome?: { webview?: { hostObjects: { budgetFile: BudgetFile } } };
}

function budgetFile(): BudgetFile | undefined {
  return (window as WindowsApp).chrome?.webview?.hostObjects.budgetFile;
}

export function isWindowsApp(): boolean {
  return budgetFile() !== undefined;
}

/** The file that the Windows app keeps the budget in, or undefined in a browser. */
export function windowsFile(): SavedEvents | undefined {
  const file = budgetFile();

  if (!file) {
    return undefined;
  }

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
