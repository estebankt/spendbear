import path from 'node:path';

export const APP_URL = 'http://localhost:3123';
export const API_URL = 'http://127.0.0.1:5109';
/** Plays Auth0 and OpenAI */
export const STAND_IN_URL = 'https://localhost:9443';

/** Only signs sessions of the local test app */
export const SESSION_SECRET = '0123456789012345678901234567890123456789012345678901234567890123';

export const appEnv = {
  // The Auth0 SDK doesn't accept "localhost" as a domain, so this sends another name there
  NODE_OPTIONS: `--require ${path.join(__dirname, 'redirect-auth0.cjs')}`,
  NODE_EXTRA_CA_CERTS: path.join(__dirname, '.certs/cert.pem'),
  AUTH0_SECRET: SESSION_SECRET,
  APP_BASE_URL: APP_URL,
  AUTH0_DOMAIN: 'auth.example.test',
  AUTH0_CLIENT_ID: 'test',
  AUTH0_CLIENT_SECRET: 'test',
  AUTH0_AUDIENCE: 'api',
  BACKEND_URL: API_URL,
};
