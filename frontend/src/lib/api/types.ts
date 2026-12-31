/** What we send to the backend. Its responses are in responses.ts. */

export type {
  ApiBudget,
  ApiCategory,
  ApiMonthlySummary,
  ApiNotification,
  ApiAlertPreferences,
  ApiNotificationPage,
  ApiRangeSummary,
  ApiParsedTransaction,
  ApiStatementUpload,
  ApiStatementUploadSummary,
  ApiTransaction,
  ApiTransactionPage,
  ApiUser,
  ImportStatus,
} from './responses';

export interface TransactionListParams {
  startDate?: string;
  endDate?: string;
  categoryId?: string;
  type?: string;
  /** Part of the description */
  search?: string;
  pageNumber?: number;
  pageSize?: number;
}

export interface BudgetListParams {
  activeOnly?: boolean;
  categoryId?: string;
  date?: string;
  /** With `to`: every period that shares a day with these days */
  from?: string;
  to?: string;
}

export interface NotificationListParams {
  status?: string;
  type?: string;
  unreadOnly?: boolean;
  pageNumber?: number;
  pageSize?: number;
}

/** What the customer changed in one row. Missing means unchanged. */
export interface ParsedTransactionEdit {
  newCategoryId?: string;
  date?: string;
  description?: string;
  amount?: number;
  isIncluded?: boolean;
}

export interface UpdateParsedTransactionsInput {
  updates: ({ parsedTransactionId: string } & ParsedTransactionEdit)[];
}
