import { Back } from './Back';
import { ActionForm } from './ActionForm';
import { send } from './api';
import { Field } from './Field';

export function PasswordPage() {
  return (
    <main>
      <title>Change password · Budget Ledger</title>
      <Back />
      <h1>Change password</h1>
      <ActionForm
        button="Change password"
        done="Changed. Your other devices are signed out."
        action={(read) =>
          send(
            'auth/password',
            { current: read('current'), new: read('new') },
            'PUT',
          )
        }
      >
        <Field
          label="Current password"
          name="current"
          type="password"
          autoComplete="current-password"
        />
        <Field
          label="New password (at least 12 characters)"
          name="new"
          type="password"
          autoComplete="new-password"
        />
      </ActionForm>
    </main>
  );
}
