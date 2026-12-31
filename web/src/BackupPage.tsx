import { Back } from './Back';
import { useState } from 'react';
import { ActionForm } from './ActionForm';
import { backUp, deleteAll, Problem, restore } from './api';
import { today } from './dates';
import { download } from './download';
import { isWindowsApp } from './edition';
import { Field } from './Field';

/** Only for the browser edition, where nobody else has a copy. */
export function BackupPage() {
  const [copy, setCopy] = useState<File>();
  const here = isWindowsApp() ? 'computer' : 'browser';

  return (
    <main>
      <title>Backup · Budget Ledger</title>
      <Back />
      <h1>Backup</h1>
      <p>
        {isWindowsApp()
          ? 'Your budget is only on this computer, and removing the app deletes it.'
          : 'Your budget is only in this browser. Clearing the browser’s data deletes it, and some browsers delete it when you haven’t opened it for a while.'}{' '}
        Nobody else has a copy, so keep one yourself.
      </p>
      <ActionForm
        button="Download a copy"
        done="Done. Keep the file somewhere safe: anyone who has it can read it."
        action={async () => {
          download(`budget-${today()}.txt`, 'text/plain', await backUp());
        }}
      />
      <h2>Use a copy</h2>
      <p>This replaces your whole budget here.</p>
      <ActionForm
        button="Replace with this copy"
        done="Done. This is the budget from your copy."
        action={async () => {
          if (!copy) {
            throw new Problem('Choose your copy first.');
          }

          await restore(await copy.text());
          setCopy(undefined);
        }}
      >
        <Field
          label="Your copy"
          type="file"
          accept=".txt"
          required={false}
          onChange={(event) => {
            setCopy(event.target.files?.[0]);
          }}
        />
      </ActionForm>
      <h2>Delete everything</h2>
      <details>
        <summary>Delete this budget from this {here}</summary>
        <p>This can’t be undone. You get the example money back.</p>
        <ActionForm
          button="Delete everything"
          done="Deleted."
          action={deleteAll}
        />
      </details>
    </main>
  );
}
