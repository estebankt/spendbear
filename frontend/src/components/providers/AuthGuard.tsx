'use client';

import { useUser } from '@auth0/nextjs-auth0/client';
import { apiErrorMessage, isSignedOut } from '@/lib/api/client';
import Button from '@/components/ui/Button';
import { useCurrentUser, useRegister } from '@/lib/hooks/use-identity';
import Card from '@/components/ui/Card';
import Skeleton from '@/components/ui/Skeleton';
import StateMessage from '@/components/ui/StateMessage';

export default function AuthGuard({ children }: { children: React.ReactNode }) {
  const { user: auth0User, isLoading: auth0Loading } = useUser();
  const { isLoading: backendLoading, error: backendError } = useCurrentUser();
  const registerMutation = useRegister();

  const is404 =
    backendError &&
    'response' in (backendError as unknown as Record<string, unknown>) &&
    (backendError as unknown as { response?: { status?: number } }).response?.status === 404;

  // Show loading while Auth0 or backend user is loading, or while the account is created
  if (auth0Loading || backendLoading || registerMutation.isPending) {
    return (
      <div role="status" className="mx-auto max-w-7xl">
        <span className="sr-only">Loading your account</span>
        <Skeleton className="mb-4 h-10 w-48" />
        <Skeleton className="mb-4 h-20 w-full" />
        <Skeleton className="h-80 w-full" />
      </div>
    );
  }

  // Logging in alone never creates an account, also not after deleting it
  if (is404 && auth0User && registerMutation.isIdle) {
    const create = () =>
      registerMutation.mutate({
        firstName: auth0User.given_name || auth0User.nickname || 'User',
        lastName: auth0User.family_name || '',
      });
    return (
      <Card className="mx-auto max-w-md">
        <StateMessage
          kind="empty"
          title="Create your SpendBear account"
          description={`There is no account for ${auth0User.email ?? 'this login'} yet.`}
          action={
            <>
              <Button variant="secondary" size="sm" href="/auth/logout">Log out</Button>
              <Button size="sm" onClick={create}>Create account</Button>
            </>
          }
        />
        <p className="border-t px-card py-3 text-center text-xs text-muted">
          See our <a href="/terms" className="underline hover:text-ink">terms</a> and{' '}
          <a href="/privacy" className="underline hover:text-ink">privacy policy</a>.
        </p>
      </Card>
    );
  }

  // If there's any unrecoverable error (non-404, or failed registration), show error
  const error = registerMutation.error ?? backendError;
  if ((backendError && !is404 && !registerMutation.isSuccess) || registerMutation.isError) {
    return (
      <StateMessage
        kind="error"
        title={registerMutation.isError ? 'Your account could not be created' : 'Your profile could not be loaded'}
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
