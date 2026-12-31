import { z } from 'zod';

export const createTransactionSchema = z.object({
  amount: z.number().positive('Amount must be positive'),
  currency: z.literal('USD'), // The only one we support for now
  date: z.string().min(1, 'Date is required'),
  description: z.string().min(1, 'Description is required'),
  categoryId: z.guid('Please select a category'),
  type: z.enum(['Income', 'Expense']),
});

export const updateTransactionSchema = createTransactionSchema;

// Must match the backend's BudgetPeriod
const budgetPeriodSchema = z.enum(['Daily', 'Weekly', 'Monthly', 'Yearly']);

export const createBudgetSchema = z.object({
  name: z.string().min(1, 'Name is required').max(50),
  amount: z.number().positive('Amount must be positive'),
  currency: z.literal('USD'), // The only one we support for now
  period: budgetPeriodSchema,
  startDate: z.string().min(1, 'Start date is required'),
  categoryId: z.guid().nullable().optional(),
  warningThreshold: z.number().min(1).max(100),
});

export const updateBudgetSchema = z.object({
  name: z.string().min(1, 'Name is required').max(50),
  amount: z.number().positive('Amount must be positive'),
  period: budgetPeriodSchema,
  startDate: z.string().min(1, 'Start date is required'),
  categoryId: z.guid().nullable().optional(),
  warningThreshold: z.number().min(1).max(100),
});

export const createCategorySchema = z.object({
  name: z.string().min(1, 'Name is required'),
  description: z.string().optional(),
});

export const registerUserSchema = z.object({
  firstName: z.string().min(1),
  lastName: z.string().min(1),
});

export const updateProfileSchema = z.object({
  firstName: z.string().trim().min(1, 'First name is required').max(100),
  lastName: z.string().trim().max(100),
});

export type UpdateProfileInput = z.infer<typeof updateProfileSchema>;
export type CreateTransactionInput = z.infer<typeof createTransactionSchema>;
export type UpdateTransactionInput = z.infer<typeof updateTransactionSchema>;
export type CreateBudgetInput = z.infer<typeof createBudgetSchema>;
export type UpdateBudgetInput = z.infer<typeof updateBudgetSchema>;
export type CreateCategoryInput = z.infer<typeof createCategorySchema>;
export type RegisterUserInput = z.infer<typeof registerUserSchema>;
