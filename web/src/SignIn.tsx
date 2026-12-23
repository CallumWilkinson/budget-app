import { useQueryClient } from '@tanstack/react-query';
import { useEffect, useState } from 'react';
import { ActionForm } from './ActionForm';
import { send } from './api';
import { Field } from './Field';

export function SignIn() {
  const [isNew, setIsNew] = useState(false);
  const queries = useQueryClient();

  // Whoever signs in next on this phone must not see the last person's money.
  useEffect(() => {
    queries.removeQueries({
      predicate: ({ queryKey }) => queryKey[0] !== 'auth/me',
    });
  }, [queries]);

  return (
    <main className="sign-in">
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
    </main>
  );
}
