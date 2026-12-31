import { NextRequest, NextResponse } from 'next/server';
import { auth0 } from '@/lib/auth0';
import { BACKEND_URL } from '@/lib/api/server-proxy';

// Never log the request or the response here: both hold the customer's bank statement.
export async function POST(req: NextRequest) {
  let token: string | undefined;
  try {
    token = (await auth0.getAccessToken())?.token;
  } catch {
    // No session. Handled below.
  }
  if (!token) {
    return NextResponse.json({ error: 'Unauthorized' }, { status: 401 });
  }

  try {
    const file = (await req.formData()).get('file');
    if (!(file instanceof Blob)) {
      return NextResponse.json({ code: 'Upload.NoFile', message: 'Choose a PDF file.' }, { status: 400 });
    }

    const formData = new FormData();
    formData.append('file', file);

    const response = await fetch(new URL('/api/statement-import/upload', BACKEND_URL), {
      method: 'POST',
      headers: { Authorization: `Bearer ${token}` },
      body: formData,
    });

    const isJson = response.headers.get('content-type')?.includes('json');
    const body = isJson ? await response.json() : null;
    if (!response.ok) {
      console.error('[UPLOAD] Backend refused the statement', { status: response.status, code: body?.code });
    }
    return NextResponse.json(body, { status: response.status });
  } catch (error) {
    console.error('[UPLOAD] Could not reach the backend', error instanceof Error ? error.message : error);
    return NextResponse.json({ code: 'Backend.Unreachable', message: 'SpendBear is not responding right now. Try again in a minute.' }, { status: 502 });
  }
}
