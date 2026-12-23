import { useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';
import { ActionForm } from './ActionForm';
import { send } from './api';
import { Field } from './Field';
import { goTo, useRoute } from './route';

export function SignIn() {
  const queries = useQueryClient();
  const [page, invite] = useRoute();
  const isInvited = page === 'join';
  const [isNew, setIsNew] = useState(isInvited);

  return (
    <>
      <title>Sign in · Budget Ledger</title>
      <h1>Budget Ledger</h1>
      <p className="muted">
        {isInvited
          ? 'You’re invited to share a budget. Create an account to join it.'
          : 'Give every dollar a job.'}
      </p>
      <ActionForm
        key={String(isNew)}
        button={isNew ? 'Create account' : 'Sign in'}
        action={async (read) => {
          await send(isNew ? 'auth/register' : 'auth/login', {
            email: read('email'),
            password: read('password'),
            ...(isNew && isInvited && { invite }),
          });

          if (isInvited) {
            // Changing the page first would show an empty sign-in form until the server answers.
            await queries.invalidateQueries({ queryKey: ['auth/me'] });
            goTo('budget');
          }
        }}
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
