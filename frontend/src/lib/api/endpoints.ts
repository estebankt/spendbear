import apiClient, { parseResponse } from './client';
import {
  budgetSchema,
  categorySchema,
  monthlySummarySchema,
  alertPreferencesSchema,
  notificationPageSchema,
  rangeSummarySchema,
  statementUploadSchema,
  statementUploadSummarySchema,
  transactionPageSchema,
  transactionSchema,
  userSchema,
} from './responses';
import type {
  ApiBudget,
  ApiCategory,
  ApiMonthlySummary,
  ApiAlertPreferences,
  ApiNotificationPage,
  ApiRangeSummary,
  ApiStatementUpload,
  ApiStatementUploadSummary,
  ApiTransaction,
  ApiTransactionPage,
  ApiUser,
  BudgetListParams,
  NotificationListParams,
  TransactionListParams,
  UpdateParsedTransactionsInput,
} from './types';
import type { DateRange } from '@/lib/dates';
import type {
  CreateTransactionInput,
  UpdateTransactionInput,
  CreateBudgetInput,
  UpdateBudgetInput,
  CategoryInput,
  RegisterUserInput,
  UpdateProfileInput,
} from './schemas';

export const identityApi = {
  me: async (): Promise<ApiUser> => {
    const { data } = await apiClient.get('/identity/me');
    return parseResponse(userSchema, data);
  },
  register: async (input: RegisterUserInput): Promise<void> => {
    await apiClient.post('/identity/register', input);
  },
  exportData: async (): Promise<Blob> => {
    const { data } = await apiClient.get('/identity/me/export', { responseType: 'blob', timeout: 60000 });
    return data;
  },
  update: async (input: UpdateProfileInput): Promise<void> => {
    await apiClient.put('/identity/me', input);
  },
  sendPasswordReset: async (): Promise<void> => {
    await apiClient.post('/account/password-reset');
  },
  deleteAccount: async (): Promise<void> => {
    await apiClient.delete('/identity/me', { timeout: 60000 });
  },
};

export const transactionApi = {
  list: async (params?: TransactionListParams): Promise<ApiTransactionPage> => {
    const { data } = await apiClient.get('/transactions', { params });
    return parseResponse(transactionPageSchema, data);
  },
  exportCsv: async (params: TransactionListParams): Promise<Blob> => {
    const { data } = await apiClient.get('/transactions/export', { params, responseType: 'text', timeout: 60000 });
    // The mark at the start tells Excel that the text is UTF-8
    return new Blob(['\ufeff', data], { type: 'text/csv;charset=utf-8' });
  },
  create: async (input: CreateTransactionInput): Promise<ApiTransaction> => {
    const { data } = await apiClient.post('/transactions', input);
    return parseResponse(transactionSchema, data);
  },
  update: async (id: string, input: UpdateTransactionInput): Promise<void> => {
    await apiClient.put(`/transactions/${id}`, input);
  },
  delete: async (id: string): Promise<void> => {
    await apiClient.delete(`/transactions/${id}`);
  },
};

export const categoryApi = {
  list: async (): Promise<ApiCategory[]> => {
    const { data } = await apiClient.get('/categories');
    return parseResponse(categorySchema.array(), data);
  },
  create: async (input: CategoryInput): Promise<ApiCategory> => {
    const { data } = await apiClient.post('/categories', input);
    return parseResponse(categorySchema, data);
  },
  update: async (id: string, input: CategoryInput): Promise<void> => {
    await apiClient.put(`/categories/${id}`, input);
  },
  /** `moveTo` is the category that takes over its transactions and budgets. */
  delete: async (id: string, moveTo: string): Promise<void> => {
    await apiClient.delete(`/categories/${id}`, { params: { moveTo } });
  },
};

export const budgetApi = {
  list: async (params?: BudgetListParams): Promise<ApiBudget[]> => {
    const { data } = await apiClient.get('/budgets', { params });
    return parseResponse(budgetSchema.array(), data);
  },
  create: async (input: CreateBudgetInput): Promise<ApiBudget> => {
    const { data } = await apiClient.post('/budgets', input);
    return parseResponse(budgetSchema, data);
  },
  update: async (id: string, input: UpdateBudgetInput): Promise<void> => {
    await apiClient.put(`/budgets/${id}`, input);
  },
  setPaused: async (id: string, isPaused: boolean): Promise<void> => {
    await apiClient.put(`/budgets/${id}/paused`, { isPaused });
  },
  delete: async (id: string): Promise<void> => {
    await apiClient.delete(`/budgets/${id}`);
  },
};

export const analyticsApi = {
  monthlySummary: async (year: number, month: number): Promise<ApiMonthlySummary> => {
    const { data } = await apiClient.get('/analytics/monthly', {
      params: { year, month },
    });
    return parseResponse(monthlySummarySchema, data);
  },
  rangeSummary: async ({ from, to }: DateRange): Promise<ApiRangeSummary> => {
    const { data } = await apiClient.get('/analytics/summary', { params: { from, to } });
    return parseResponse(rangeSummarySchema, data);
  },
};

export const notificationApi = {
  preferences: async (): Promise<ApiAlertPreferences> => {
    const { data } = await apiClient.get('/notifications/preferences');
    return parseResponse(alertPreferencesSchema, data);
  },
  savePreferences: async (input: ApiAlertPreferences): Promise<void> => {
    await apiClient.put('/notifications/preferences', input);
  },
  list: async (params?: NotificationListParams): Promise<ApiNotificationPage> => {
    const { data } = await apiClient.get('/notifications', { params });
    return parseResponse(notificationPageSchema, data);
  },
  markRead: async (id: string): Promise<void> => {
    await apiClient.put(`/notifications/${id}/read`);
  },
  markAllRead: async (): Promise<void> => {
    await apiClient.put('/notifications/read');
  },
};

export const statementImportApi = {
  /** @param onProgress gets the uploaded part, from 0 to 100 */
  upload: async (file: File, onProgress: (percent: number) => void): Promise<ApiStatementUpload> => {
    const formData = new FormData();
    formData.append('file', file);
    const { data } = await apiClient.post('/statement-import/upload', formData, {
      headers: { 'Content-Type': 'multipart/form-data' },
      timeout: 60000, // Slow connections. The AI works in the background afterwards
      onUploadProgress: ({ progress }) => onProgress(Math.round((progress ?? 0) * 100)),
    });
    return parseResponse(statementUploadSchema, data);
  },
  get: async (id: string): Promise<ApiStatementUpload> => {
    const { data } = await apiClient.get(`/statement-import/${id}`);
    return parseResponse(statementUploadSchema, data);
  },
  list: async (): Promise<ApiStatementUploadSummary[]> => {
    const { data } = await apiClient.get('/statement-import');
    return parseResponse(statementUploadSummarySchema.array(), data);
  },
  updateRows: async (id: string, input: UpdateParsedTransactionsInput): Promise<void> => {
    await apiClient.put(`/statement-import/${id}/transactions`, input);
  },
  confirm: async (id: string): Promise<void> => {
    await apiClient.post(`/statement-import/${id}/confirm`);
  },
  retry: async (id: string): Promise<ApiStatementUpload> => {
    const { data } = await apiClient.post(`/statement-import/${id}/retry`);
    return parseResponse(statementUploadSchema, data);
  },
  cancel: async (id: string): Promise<void> => {
    await apiClient.post(`/statement-import/${id}/cancel`);
  },
};
