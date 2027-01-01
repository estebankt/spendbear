// Plays Auth0 (keys, tokens, verified emails) and OpenAI for the browser tests. Never used by the app itself.
import fs from 'node:fs';
import https from 'node:https';
import * as jose from 'jose';

const issuer = 'https://localhost:9443/';
const { publicKey, privateKey } = await jose.generateKeyPair('RS256');
const jwk = { ...(await jose.exportJWK(publicKey)), kid: 'test', alg: 'RS256', use: 'sig' };
const failedOnce = new Set();
/** What the app asked Auth0 to do, for the tests */
const calls = [];
/** Customers who opened the link in the email */
const confirmed = new Set();

const tls = { key: fs.readFileSync('.certs/key.pem'), cert: fs.readFileSync('.certs/cert.pem') };
https.createServer(tls, async (request, response) => {
  let body = '';
  for await (const chunk of request) body += chunk;
  const url = new URL(request.url, issuer);
  const json = (value, status = 200) => {
    response.writeHead(status, { 'content-type': 'application/json' });
    response.end(JSON.stringify(value));
  };

  if (request.method === 'DELETE' && url.pathname.startsWith('/api/v2/users/')) {
    calls.push(`removed ${decodeURIComponent(url.pathname.slice('/api/v2/users/'.length))}`);
    response.writeHead(204);
    return response.end();
  }

  switch (url.pathname) {
    case '/.well-known/openid-configuration':
      return json({
        issuer,
        jwks_uri: `${issuer}jwks`,
        authorization_endpoint: `${issuer}authorize`,
        token_endpoint: `${issuer}oauth/token`,
        userinfo_endpoint: `${issuer}userinfo`,
        end_session_endpoint: `${issuer}oidc/logout`,
      });
    case '/jwks':
      return json({ keys: [jwk] });
    case '/token-for-tests':
      return json({
        token: await new jose.SignJWT({ scope: 'openid profile email' })
          .setProtectedHeader({ alg: 'RS256', kid: 'test' })
          .setSubject(url.searchParams.get('sub'))
          .setIssuer(issuer)
          .setAudience('api')
          .setIssuedAt()
          .setExpirationTime('1h')
          .sign(privateKey),
      });
    case '/userinfo': {
      const { sub } = jose.decodeJwt(request.headers.authorization.slice('Bearer '.length));
      return json({ sub, email: `${sub.split('|')[1]}@example.com`, email_verified: !sub.includes('unverified') || confirmed.has(sub) });
    }
    case '/oauth/token':
      return json({ access_token: 'management', token_type: 'Bearer', expires_in: 60 });
    case '/dbconnections/change_password':
      calls.push(`password reset for ${JSON.parse(body).email}`);
      return response.end("We've just sent you an email to reset your password.");
    case '/confirm-for-tests':
      confirmed.add(url.searchParams.get('sub'));
      return json({});
    case '/calls':
      return json(calls);
    case '/v1/chat/completions':
      return answerAsOpenAi(body, json, response);
    default:
      response.writeHead(200, { 'content-type': 'text/html' });
      response.end('<h1>Stand-in for Auth0</h1>');
  }
}).listen(9443, '127.0.0.1');

/** A statement line is "ROW date|description|amount|currency". "FAIL-ONCE id" is refused the first time. */
async function answerAsOpenAi(body, json, response) {
  const statement = JSON.parse(body).messages.at(-1).content;
  const failure = statement.match(/FAIL-ONCE \S+/)?.[0];
  if (failure && !failedOnce.has(failure)) {
    failedOnce.add(failure);
    return json({ error: { message: 'The model does not exist', type: 'invalid_request_error', code: 'model_not_found' } }, 404);
  }

  // Like OpenAI, it writes the answer bit by bit
  const send = (content, finish_reason = null) => {
    const choices = [{ index: 0, finish_reason, delta: { role: 'assistant', content } }];
    response.write(`data: ${JSON.stringify({ id: 'test', object: 'chat.completion.chunk', created: 1, model: 'test', choices })}\n\n`);
  };
  response.writeHead(200, { 'content-type': 'text/event-stream' });
  send('{"transactions": [');
  const transactions = [...statement.matchAll(/ROW ([^|]+)\|([^|]+)\|([^|]+)\|([A-Z]{3})/g)].map(
    ([, date, description, amount, currency]) => ({
      date, description, amount: Number(amount), currency, suggestedCategoryName: 'Groceries', originalText: description,
    })
  );
  for (const [index, transaction] of transactions.entries()) {
    await new Promise((resolve) => setTimeout(resolve, 1500));
    send((index > 0 ? ',' : '') + JSON.stringify(transaction));
  }
  send(']}', 'stop');
  response.end('data: [DONE]\n\n');
}
