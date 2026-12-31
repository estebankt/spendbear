import { z } from 'zod';

/**
 * What the backend sends. Every response is checked against these, so a change on one side shows
 * up as a clear error instead of "undefined" or a wrong amount on the page.
 */

const paginated = <T extends z.ZodType>(item: T) =>
  z.object({
    items: z.array(item),
    pageNumber: z.number(),
    pageSize: z.number(),
    totalCount: z.number(),
    totalPages: z.number(),
  });

export const userSchema = z.object({
  id: z.string(),
  email: z.string(),
  firstName: z.string(),
  lastName: z.string(),
});

export const categorySchema = z.object({
  id: z.string(),
  name: z.string(),
  description: z.string().nullish(),
  isSystemCategory: z.boolean(),
  icon: z.string().nullish(),
  color: z.string().nullish(),
});

export const transactionSchema = z.object({
  id: z.string(),
  amount: z.number(),
  currency: z.string(),
  date: z.string(),
  description: z.string(),
  categoryId: z.string(),
  type: z.enum(['Income', 'Expense']),
  notes: z.string().nullish(),
});

/** The totals cover every matching transaction, not only this page. */
export const transactionPageSchema = paginated(transactionSchema).extend({
  totalIncome: z.number(),
  totalExpense: z.number(),
  /** Transactions in other currencies, which the totals leave out */
  otherCurrencies: z.number(),
});

export const budgetSchema = z.object({
  id: z.string(),
  // Shared by every period of the same budget
  seriesId: z.string(),
  name: z.string(),
  amount: z.number(),
  currency: z.string(),
  period: z.enum(['Daily', 'Weekly', 'Monthly', 'Yearly']),
  startDate: z.string(),
  endDate: z.string(),
  categoryId: z.string().nullish(),
  currentSpent: z.number(),
  remainingAmount: z.number(),
  percentageUsed: z.number(),
  warningThreshold: z.number(),
  alertLevels: z.number().array(),
  isPaused: z.boolean(),
  hasEnded: z.boolean(),
  isExceeded: z.boolean(),
  warningTriggered: z.boolean(),
});

export const monthlySummarySchema = z.object({
  periodStart: z.string(),
  periodEnd: z.string(),
  totalIncome: z.number(),
  totalExpense: z.number(),
  netBalance: z.number(),
  spendingByCategory: z.record(z.string(), z.number()),
  incomeByCategory: z.record(z.string(), z.number()),
});

const periodTotalsSchema = z.object({
  from: z.string(),
  to: z.string(),
  totalIncome: z.number(),
  totalExpense: z.number(),
  spendingByCategory: z.record(z.string(), z.number()),
});

export const rangeSummarySchema = z.object({
  current: periodTotalsSchema,
  /** The earlier period to compare with */
  previous: periodTotalsSchema,
  /** Only days with spending */
  dailySpending: z.array(z.object({ date: z.string(), amount: z.number() })),
});

// New types and statuses may be added, and the page handles any
export const notificationSchema = z.object({
  id: z.string(),
  type: z.string(),
  status: z.string(),
  title: z.string(),
  message: z.string(),
  createdAt: z.string(),
});

export const notificationPageSchema = paginated(notificationSchema);

const importStatusSchema = z.enum(['Uploading', 'Parsing', 'PendingReview', 'Confirmed', 'Failed', 'Cancelled']);

export const parsedTransactionSchema = z.object({
  id: z.string(),
  date: z.string(),
  description: z.string(),
  amount: z.number(),
  currency: z.string(),
  suggestedCategoryId: z.string(),
  confirmedCategoryId: z.string().nullish(),
  isIncluded: z.boolean(),
  /** The amount isn't in the statement's text */
  needsCheck: z.boolean(),
  /** The transaction in the ledger that this row looks like */
  possibleDuplicate: z.object({ date: z.string(), description: z.string() }).nullish(),
});

export const statementUploadSchema = z.object({
  id: z.string(),
  originalFileName: z.string(),
  uploadedAt: z.string(),
  status: importStatusSchema,
  errorMessage: z.string().nullish(),
  canRetry: z.boolean(),
  /** Rows that could not be used */
  leftOutRows: z.number(),
  /** Only while it is being read. The percentage is an estimate */
  progress: z.object({ transactionsFound: z.number(), percent: z.number() }).nullish(),
  parsedTransactions: z.array(parsedTransactionSchema),
});

export const statementUploadSummarySchema = z.object({
  id: z.string(),
  originalFileName: z.string(),
  uploadedAt: z.string(),
  status: importStatusSchema,
  transactionCount: z.number(),
});

export const alertPreferencesSchema = z.object({
  nearLimit: z.boolean(),
  overLimit: z.boolean(),
  defaultWarningPercent: z.number(),
});

export type ApiAlertPreferences = z.infer<typeof alertPreferencesSchema>;
export type ApiUser = z.infer<typeof userSchema>;
export type ApiCategory = z.infer<typeof categorySchema>;
export type ApiTransaction = z.infer<typeof transactionSchema>;
export type ApiTransactionPage = z.infer<typeof transactionPageSchema>;
export type ApiBudget = z.infer<typeof budgetSchema>;
export type ApiMonthlySummary = z.infer<typeof monthlySummarySchema>;
export type ApiRangeSummary = z.infer<typeof rangeSummarySchema>;
export type ApiNotification = z.infer<typeof notificationSchema>;
export type ApiNotificationPage = z.infer<typeof notificationPageSchema>;
export type ImportStatus = z.infer<typeof importStatusSchema>;
export type ApiParsedTransaction = z.infer<typeof parsedTransactionSchema>;
export type ApiStatementUpload = z.infer<typeof statementUploadSchema>;
export type ApiStatementUploadSummary = z.infer<typeof statementUploadSummarySchema>;
