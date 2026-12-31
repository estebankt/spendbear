import { NextResponse } from 'next/server';
import { auth0 } from '@/lib/auth0';

const DATABASE = process.env.AUTH0_DATABASE_CONNECTION || 'Username-Password-Authentication';

/** Asks Auth0 to email the customer a link to choose a new password. */
export async function POST() {
  const session = await auth0.getSession();
  if (!session?.user) return NextResponse.json({ message: 'Unauthorized' }, { status: 401 });

  const { sub, email } = session.user;
  if (!sub.startsWith('auth0|') || !email) {
    return NextResponse.json({ message: 'Your login has no password in SpendBear.' }, { status: 400 });
  }

  try {
    const response = await fetch(`https://${process.env.AUTH0_DOMAIN}/dbconnections/change_password`, {
      method: 'POST',
      headers: { 'content-type': 'application/json' },
      body: JSON.stringify({ client_id: process.env.AUTH0_CLIENT_ID, email, connection: DATABASE }),
      signal: AbortSignal.timeout(8000),
    });
    if (response.ok) return new NextResponse(null, { status: 204 });
    console.error('[Auth0] The password reset was refused with', response.status);
  } catch (error) {
    console.error('[Auth0] The password reset failed', error);
  }
  return NextResponse.json({ message: 'The email could not be sent. Try again in a few minutes.' }, { status: 502 });
}
