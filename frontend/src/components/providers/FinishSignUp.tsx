'use client';

import { useState } from 'react';
import type { User } from '@auth0/nextjs-auth0/types';
import Button from '@/components/ui/Button';
import Card from '@/components/ui/Card';
import Logo from '@/components/ui/Logo';
import { apiErrorMessage, errorCode, isSignedOut } from '@/lib/api/client';
import { EMAIL_NOT_CONFIRMED, useRegister, useRegisterOnceConfirmed } from '@/lib/hooks/use-identity';

/** For a login without an account. Takes the whole page, because nothing in the menu works yet. */
export default function FinishSignUp({ user }: { user: User }) {
  const register = useRegister();
  const input = {
    firstName: user.given_name || user.nickname || 'User',
    lastName: user.family_name || '',
  };
  // A login with an unconfirmed address is always a new one, so that customer just signed up
  const isWaiting = user.email_verified === false || errorCode(register.error) === EMAIL_NOT_CONFIRMED;

  return (
    <div data-density="compact" className="flex min-h-dvh flex-col bg-canvas">
      <header className="flex items-center justify-between px-gutter py-3">
        <Logo />
        <Button variant="secondary" size="sm" href="/auth/logout">Log out</Button>
      </header>
      <main className="flex flex-1 items-center justify-center px-gutter py-section">
        <Card className="w-full max-w-md">
          {isWaiting ? (
            <ConfirmEmail email={user.email} input={input} />
          ) : (
            <Step
              title="Create your SpendBear account"
              problem={register.error}
              action={
                <Button size="sm" onClick={() => register.mutate(input)} disabled={register.isPending}>
                  {register.isPending ? 'Creating...' : 'Create account'}
                </Button>
              }
            >
              <p>There is no account for <Address email={user.email} /> yet.</p>
            </Step>
          )}
          <p className="border-t px-card py-3 text-center text-xs text-muted">
            See our <a href="/terms" className="underline hover:text-ink">terms</a> and{' '}
            <a href="/privacy" className="underline hover:text-ink">privacy policy</a>.
          </p>
        </Card>
      </main>
    </div>
  );
}

function ConfirmEmail({ email, input }: { email?: string; input: Parameters<typeof useRegisterOnceConfirmed>[0] }) {
  const [hasAsked, setHasAsked] = useState(false);
  const check = useRegisterOnceConfirmed(input);

  return (
    <Step
      title="Check your email"
      problem={check.error}
      note={hasAsked && !check.isFetching && check.data === false ? 'Not confirmed yet. Open the link in the email first.' : undefined}
      action={
        <Button size="sm" onClick={() => check.refetch().then(() => setHasAsked(true))} disabled={check.isFetching && hasAsked}>
          I opened the link
        </Button>
      }
    >
      <p>We sent a link to <Address email={email} />. Open it to confirm your address, and your account is ready.</p>
      <p>This page continues by itself. If the email isn&apos;t there, look in your spam folder.</p>
    </Step>
  );
}

const Address = ({ email }: { email?: string }) => (
  <span className="break-words font-medium text-ink">{email ?? 'this login'}</span>
);

interface StepProps {
  title: string;
  children: React.ReactNode;
  action: React.ReactNode;
  note?: string;
  /** Why the last try failed */
  problem: unknown;
}

function Step({ title, children, action, note, problem }: StepProps) {
  const message = problem ? apiErrorMessage(problem, 'Something went wrong on our side. Try again.') : note;
  return (
    <div className="px-card py-10 text-center">
      <h1 className="text-lg font-semibold tracking-tight text-ink">{title}</h1>
      <div className="mx-auto mt-2 max-w-sm space-y-2 text-pretty text-sm text-muted">{children}</div>
      <div className="mt-5 flex justify-center">
        {isSignedOut(problem) ? <Button size="sm" href="/auth/login">Sign in</Button> : action}
      </div>
      <p role="status" className="mt-3 text-sm text-ink empty:hidden">{message}</p>
    </div>
  );
}
