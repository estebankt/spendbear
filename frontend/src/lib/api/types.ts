/**
 * Backend API response types
 * These map directly to the backend API contracts
 */

// Paginated response wrapper
export interface PaginatedResponse<T> {
  items: T[];
  pageNumber: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

// Problem details error response (RFC 7807)
export interface ProblemDetails {
  type?: string;
  title?: string;
  status?: number;
  detail?: string;
  errors?: Record<string, string[]>;
}

// Identity
export interface ApiUser {
  id: string;
  email: string;
  firstName: string;
  lastName: string;
}

// Categories
export interface ApiCategory {
  id: string;
  name: string;
  description?: string;
  isSystemCategory: boolean;
}

// Transactions
export interface ApiTransaction {
  id: string;
  amount: number;
  currency: string;
  date: string;
  description: string;
  categoryId: string;
  type: string; // "Income" | "Expense"
}

export interface TransactionListParams {
  startDate?: string;
  endDate?: string;
  categoryId?: string;
  type?: string;
  pageNumber?: number;
  pageSize?: number;
}

// Budgets
export interface ApiBudget {
  id: string;
  name: string;
  amount: number;
  currency: string;
  period: string; // "Daily" | "Weekly" | "Monthly" | "Yearly"
  startDate: string;
  endDate?: string;
  categoryId?: string | null;
  currentSpent: number;
  remainingAmount: number;
  percentageUsed: number;
  warningThreshold: number;
  isExceeded: boolean;
  warningTriggered: boolean;
}

export interface BudgetListParams {
  activeOnly?: boolean;
  categoryId?: string;
  date?: string;
}

// Analytics
export interface ApiMonthlySummary {
  periodStart: string;
  periodEnd: string;
  totalIncome: number;
  totalExpense: number;
  netBalance: number;
  spendingByCategory: Record<string, number>;
  incomeByCategory: Record<string, number>;
}

// Notifications
export interface ApiNotification {
  id: string;
  type: string; // "BudgetWarning" | "BudgetExceeded" | "BudgetCreated" | "TransactionCreated"
  status: string; // "Pending" | "Sent" | "Failed" | "Read"
  title: string;
  message: string;
  createdAt: string;
  actionUrl?: string;
}

export interface NotificationListParams {
  status?: string;
  type?: string;
  unreadOnly?: boolean;
  pageNumber?: number;
  pageSize?: number;
}

// Statement Import
export type ImportStatus =
  | 'Uploading'
  | 'Parsing'
  | 'PendingReview'
  | 'Confirmed'
  | 'Failed'
  | 'Cancelled';

export interface ApiParsedTransaction {
  id: string;
  date: string;
  description: string;
  amount: number;
  currency: string;
  suggestedCategoryId: string;
  confirmedCategoryId?: string;
  isIncluded: boolean;
  /** The amount isn't in the statement's text */
  needsCheck: boolean;
  /** The transaction in the ledger that this row looks like */
  possibleDuplicate?: { date: string; description: string } | null;
}

export interface ApiStatementUpload {
  id: string;
  originalFileName: string;
  uploadedAt: string;
  status: ImportStatus;
  errorMessage?: string;
  canRetry: boolean;
  /** Rows that could not be used */
  leftOutRows: number;
  parsedTransactions: ApiParsedTransaction[];
}

export interface ApiStatementUploadSummary {
  id: string;
  originalFileName: string;
  uploadedAt: string;
  status: ImportStatus;
  transactionCount: number;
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
