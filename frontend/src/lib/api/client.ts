import axios from 'axios';
import type { z } from 'zod';

const apiClient = axios.create({
  baseURL: '/api/backend',
  timeout: 30000, // The backend can need a while to wake up
  headers: {
    'Content-Type': 'application/json',
  },
});

/** The backend answered with something this version of the app doesn't understand. */
export class InvalidResponseError extends Error {
  name = 'InvalidResponseError';
}

/** Sends an error in the browser to our own logs. The address goes without its query, which can hold a search. */
export function reportError(error: Error): void {
  const report = { page: window.location.pathname, message: `${error.name}: ${error.message}`, stack: error.stack };
  apiClient.post('/client-errors', report).catch(() => {
    // Signed out or offline. There is nobody to tell
  });
}

/** Checks a response before the app uses it. */
export function parseResponse<T extends z.ZodType>(schema: T, data: unknown): z.infer<T> {
  const result = schema.safeParse(data);
  if (result.success) return result.data;

  // Where it went wrong, but not the values: those are the customer's finances
  const issues = result.error.issues.map((issue) => `${issue.path.join('.')}: ${issue.code}`);
  const error = new InvalidResponseError(`Unexpected response: ${issues.slice(0, 5).join(', ')}`);
  console.error('[API]', error.message);
  reportError(error);
  throw error;
}

const status = (error: unknown) => (axios.isAxiosError(error) ? error.response?.status : undefined);

/** The API's name for what went wrong, such as "User.EmailNotVerified". */
export const errorCode = (error: unknown): string | undefined =>
  axios.isAxiosError(error) ? error.response?.data?.code : undefined;

export const isNotFound = (error: unknown) => status(error) === 404;

export const isSignedOut = (error: unknown) => status(error) === 401;

/** Whether the same request may work a moment later. */
export function isTemporary(error: unknown): boolean {
  if (!axios.isAxiosError(error)) return false;
  return !error.response || error.response.status >= 500;
}

/** Why a request failed, in words for the customer. The fallback is for when we don't know. */
export function apiErrorMessage(error: unknown, fallback: string): string {
  if (error instanceof InvalidResponseError) return 'SpendBear was just updated. Reload the page.';
  if (!axios.isAxiosError(error)) return fallback;
  if (!error.response) return 'SpendBear could not be reached. Check your connection and try again.';
  if (error.response.status === 401) return 'You were signed out. Sign in again.';

  const message = error.response.data?.message;
  return typeof message === 'string' && message ? message : fallback;
}

export default apiClient;
