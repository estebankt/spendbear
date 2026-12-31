import axios from 'axios';

const apiClient = axios.create({
  baseURL: '/api/backend',
  timeout: 10000,
  headers: {
    'Content-Type': 'application/json',
  },
});

/** The reason our API gave for refusing a request, or the fallback when it gave none. */
export function apiErrorMessage(error: unknown, fallback: string): string {
  if (!axios.isAxiosError(error)) return fallback;
  const message = error.response?.data?.message;
  return typeof message === 'string' && message ? message : fallback;
}

export default apiClient;
