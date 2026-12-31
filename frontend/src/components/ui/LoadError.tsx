import { apiErrorMessage, isSignedOut } from '@/lib/api/client';
import Button from './Button';
import StateMessage from './StateMessage';

interface LoadErrorProps {
  title: string;
  /** A query's `error`, `refetch` and `isFetching` */
  query: { error: unknown; refetch: () => unknown; isFetching: boolean };
}

/** Says why something didn't load, and offers what may fix it. */
export default function LoadError({ title, query }: LoadErrorProps) {
  return (
    <StateMessage
      kind="error"
      title={title}
      description={apiErrorMessage(query.error, 'Something went wrong on our side.')}
      action={
        isSignedOut(query.error) ? (
          <Button size="sm" href="/auth/login">Sign in</Button>
        ) : (
          <Button variant="secondary" size="sm" onClick={() => query.refetch()} disabled={query.isFetching}>
            {query.isFetching ? 'Trying again...' : 'Try again'}
          </Button>
        )
      }
    />
  );
}
