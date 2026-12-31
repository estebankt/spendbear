// Plays Auth0 (keys, tokens, verified emails) and OpenAI for the browser tests. Never used by the app itself.
import fs from 'node:fs';
import https from 'node:https';
import * as jose from 'jose';

const issuer = 'https://localhost:9443/';
const { publicKey, privateKey } = await jose.generateKeyPair('RS256');
const jwk = { ...(await jose.exportJWK(publicKey)), kid: 'test', alg: 'RS256', use: 'sig' };
const failedOnce = new Set();

const tls = { key: fs.readFileSync('.certs/key.pem'), cert: fs.readFileSync('.certs/cert.pem') };
https.createServer(tls, async (request, response) => {
  let body = '';
  for await (const chunk of request) body += chunk;
  const url = new URL(request.url, issuer);
  const json = (value, status = 200) => {
    response.writeHead(status, { 'content-type': 'application/json' });
    response.end(JSON.stringify(value));
  };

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
      return json({ sub, email: `${sub.split('|')[1]}@example.com`, email_verified: !sub.includes('unverified') });
    }
    case '/v1/chat/completions':
      return answerAsOpenAi(body, json);
    default:
      response.writeHead(200, { 'content-type': 'text/html' });
      response.end('<h1>Stand-in for Auth0</h1>');
  }
}).listen(9443, '127.0.0.1');

/** A statement line is "ROW date|description|amount|currency". "FAIL-ONCE id" is refused the first time. */
async function answerAsOpenAi(body, json) {
  const statement = JSON.parse(body).messages.at(-1).content;
  const failure = statement.match(/FAIL-ONCE \S+/)?.[0];
  if (failure && !failedOnce.has(failure)) {
    failedOnce.add(failure);
    return json({ error: { message: 'The model does not exist', type: 'invalid_request_error', code: 'model_not_found' } }, 404);
  }

  await new Promise((resolve) => setTimeout(resolve, 1500));
  const transactions = [...statement.matchAll(/ROW ([^|]+)\|([^|]+)\|([^|]+)\|([A-Z]{3})/g)].map(
    ([, date, description, amount, currency]) => ({
      date, description, amount: Number(amount), currency, suggestedCategoryName: 'Groceries', originalText: description,
    })
  );
  return json({
    id: 'test', object: 'chat.completion', created: 1, model: 'test',
    choices: [{ index: 0, finish_reason: 'stop', message: { role: 'assistant', content: JSON.stringify({ transactions }) } }],
    usage: { prompt_tokens: 1, completion_tokens: 1, total_tokens: 2 },
  });
}
