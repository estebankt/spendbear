'use client';

import { useUser } from '@auth0/nextjs-auth0/client';
import Button from '@/components/ui/Button';
import Card from '@/components/ui/Card';
import { usePasswordReset } from '@/lib/hooks/use-identity';
import SettingRow from './SettingRow';

// The first part of the ID that Auth0 gives a login
const PROVIDERS: Record<string, string> = {
  'google-oauth2': 'Google',
  apple: 'Apple',
  github: 'GitHub',
  windowslive: 'Microsoft',
  facebook: 'Facebook',
};

export default function Security() {
  const { user } = useUser();
  const reset = usePasswordReset();
  if (!user) return null;

  const provider = user.sub.split('|')[0];
  const providerName = PROVIDERS[provider];

  return (
    <Card title="Security">
      <ul className="divide-y">
        {provider === 'auth0' ? (
          <SettingRow
            title="Password"
            description={
              reset.isSuccess
                ? `We sent an email to ${user.email}. Open the link in it to choose a new password.`
                : 'We send you an email with a link to choose a new one.'
            }
          >
            <Button variant="secondary" size="sm" onClick={() => reset.mutate()} disabled={reset.isPending || reset.isSuccess}>
              {reset.isPending ? 'Sending...' : reset.isSuccess ? 'Sent' : 'Send reset email'}
            </Button>
          </SettingRow>
        ) : (
          <SettingRow
            title={providerName ? `You sign in with ${providerName}` : 'You sign in with another service'}
            description={`Change your password ${providerName ? `at ${providerName}` : 'there'}. SpendBear never sees it.`}
          />
        )}
        <SettingRow title="Sign out" description="On this browser.">
          <Button variant="secondary" size="sm" href="/auth/logout">Sign out</Button>
        </SettingRow>
      </ul>
    </Card>
  );
}
