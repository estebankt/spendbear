'use client';

import { useUser } from '@auth0/nextjs-auth0/client';
import { apiErrorMessage, isSignedOut } from '@/lib/api/client';
import Button from '@/components/ui/Button';
import { useCurrentUser, useRegister } from '@/lib/hooks/use-identity';
import { useEffect, useRef } from 'react';
import Skeleton from '@/components/ui/Skeleton';
import StateMessage from '@/components/ui/StateMessage';

export default function AuthGuard({ children }: { children: React.ReactNode }) {
  const { user: auth0User, isLoading: auth0Loading } = useUser();
  const { isLoading: backendLoading, error: backendError } = useCurrentUser();
  const registerMutation = useRegister();
  const attemptedRegister = useRef(false);

  const is404 =
    backendError &&
    'response' in (backendError as unknown as Record<string, unknown>) &&
    (backendError as unknown as { response?: { status?: number } }).response?.status === 404;

  useEffect(() => {
    if (
      is404 &&
      auth0User &&
      !attemptedRegister.current &&
      !registerMutation.isPending
    ) {
      attemptedRegister.current = true;
      registerMutation.mutate({
        firstName: auth0User.given_name || auth0User.nickname || 'User',
        lastName: auth0User.family_name || '',
      });
    }
  }, [is404, auth0User, registerMutation]);

  // Show loading while Auth0 or backend user is loading, or while registration is pending/not yet attempted
  if (auth0Loading || backendLoading || registerMutation.isPending || (is404 && !registerMutation.isSuccess && !registerMutation.isError)) {
    return (
      <div role="status" className="mx-auto max-w-7xl">
        <span className="sr-only">Loading your account</span>
        <Skeleton className="mb-4 h-10 w-48" />
        <Skeleton className="mb-4 h-20 w-full" />
        <Skeleton className="h-80 w-full" />
      </div>
    );
  }

  // If there's any unrecoverable error (non-404, or failed registration), show error
  const error = registerMutation.error ?? backendError;
  if ((backendError && !is404 && !registerMutation.isSuccess) || registerMutation.isError) {
    return (
      <StateMessage
        kind="error"
        title="Your profile could not be loaded"
        description={apiErrorMessage(error, 'Something went wrong on our side.')}
        action={
          isSignedOut(error) ? (
            <Button size="sm" href="/auth/login">Sign in</Button>
          ) : (
            <Button variant="secondary" size="sm" onClick={() => window.location.reload()}>Try again</Button>
          )
        }
      />
    );
  }

  return <>{children}</>;
}
