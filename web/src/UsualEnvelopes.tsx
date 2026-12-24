import { ActionForm } from './ActionForm';
import { Problem, send } from './api';

const usual = [
  {
    group: 'Home',
    names: ['Rent or mortgage', 'Electricity', 'Phone and internet'],
  },
  { group: 'Day to day', names: ['Groceries', 'Transport', 'Eating out'] },
  { group: 'Savings', names: ['Emergency fund', 'Holiday'] },
];

/** Creates the envelopes that most households need, for somebody who has none yet. */
export function UsualEnvelopes() {
  return (
    <section className="card">
      <h2>Start with the usual ones</h2>
      <p>
        Untick what you don’t need. You can add, rename or group them later.
      </p>
      <ActionForm
        button="Create these envelopes"
        action={async (read) => {
          const envelopes = usual.flatMap(({ group, names }) =>
            names.filter((name) => read(name)).map((name) => ({ name, group })),
          );

          if (envelopes.length === 0) {
            throw new Problem('Tick at least one.');
          }

          await send('envelopes/many', { envelopes });
        }}
      >
        {usual.map(({ group, names }) => (
          <fieldset key={group} className="kinds">
            <legend>{group}</legend>
            {names.map((name) => (
              <label key={name}>
                <input type="checkbox" name={name} defaultChecked />
                {name}
              </label>
            ))}
          </fieldset>
        ))}
      </ActionForm>
    </section>
  );
}
