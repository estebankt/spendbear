'use client';

import { useUser } from '@auth0/nextjs-auth0/client';
import { apiErrorMessage, isNotFound, isSignedOut } from '@/lib/api/client';
import Button from '@/components/ui/Button';
import { useCurrentUser } from '@/lib/hooks/use-identity';
import Skeleton from '@/components/ui/Skeleton';
import StateMessage from '@/components/ui/StateMessage';
import FinishSignUp from './FinishSignUp';

interface AuthGuardProps {
  children: React.ReactNode;
  sidebar: React.ReactNode;
  mobileNav: React.ReactNode;
}

/** The frame of the app, with the page in it once the customer's account is there. */
export default function AuthGuard({ children, sidebar, mobileNav }: AuthGuardProps) {
  const { user, isLoading: isUserLoading } = useUser();
  const { data: account, isLoading: isAccountLoading, error } = useCurrentUser();

  // Logging in alone never creates an account, also not after deleting it
  if (user && !account && isNotFound(error)) return <FinishSignUp user={user} />;

  return (
    <div data-density="compact" className="flex h-dvh flex-col overflow-hidden md:flex-row">
      {sidebar}
      <main className="min-h-0 min-w-0 flex-1 overflow-y-auto scroll-pt-section px-gutter py-section">
        {isUserLoading || isAccountLoading ? (
          <div role="status" className="mx-auto max-w-7xl">
            <span className="sr-only">Loading your account</span>
            <Skeleton className="mb-4 h-10 w-48" />
            <Skeleton className="mb-4 h-20 w-full" />
            <Skeleton className="h-80 w-full" />
          </div>
        ) : error && !account ? (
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
        ) : (
          children
        )}
      </main>
      {mobileNav}
    </div>
  );
}
