import type { ManualExpense, Label } from '../types/models';
import { apiFetch } from './client';

export const getManualExpenses = (statementId: number): Promise<ManualExpense[]> =>
  apiFetch(`/statements/${statementId}/manual-expenses`);

export const addManualExpense = (
  statementId: number,
  data: { description: string; amountSek: number; date: string; label: Label }
): Promise<ManualExpense> =>
  apiFetch(`/statements/${statementId}/manual-expenses`, {
    method: 'POST',
    body: JSON.stringify(data),
  });

export const updateManualExpense = (
  id: number,
  data: { description: string; amountSek: number; date: string; label: Label }
): Promise<ManualExpense> =>
  apiFetch(`/manual-expenses/${id}`, {
    method: 'PUT',
    body: JSON.stringify(data),
  });

export const deleteManualExpense = (id: number): Promise<void> =>
  apiFetch(`/manual-expenses/${id}`, { method: 'DELETE' });
