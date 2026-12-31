/** Where the lines are kept: in the browser's database, or in the Windows app's file. */
export interface SavedEvents {
  /** The newest line, or null when nothing was ever saved. */
  lastLine: () => Promise<string | null>;
  readAll: () => Promise<string[]>;
  add: (lines: string[]) => Promise<void>;
  replaceAll: (lines: string[]) => Promise<void>;
}
