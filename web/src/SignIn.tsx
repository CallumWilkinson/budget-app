import { useState } from 'react';
import { ActionForm } from './ActionForm';
import { send } from './api';
import { Field } from './Field';

export function SignIn() {
  const [isNew, setIsNew] = useState(false);

  return (
    <>
      <title>Sign in · Budget Ledger</title>
      <h1>Budget Ledger</h1>
      <p className="muted">Give every dollar a job.</p>
      <ActionForm
        key={String(isNew)}
        button={isNew ? 'Create account' : 'Sign in'}
        action={(read) =>
          send(isNew ? 'auth/register' : 'auth/login', {
            email: read('email'),
            password: read('password'),
          })
        }
      >
        <Field label="Email" name="email" type="email" autoComplete="email" />
        <Field
          label={isNew ? 'Password (at least 12 characters)' : 'Password'}
          name="password"
          type="password"
          autoComplete={isNew ? 'new-password' : 'current-password'}
        />
      </ActionForm>
      <button
        type="button"
        className="link"
        onClick={() => {
          setIsNew(!isNew);
        }}
      >
        {isNew ? 'I already have an account' : 'Create a new account'}
      </button>
    </>
  );
}
