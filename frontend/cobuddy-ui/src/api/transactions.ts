import type { Transaction, Label } from '../types/models';
import { apiFetch } from './client';

export const getTransactions = (statementId: number, label?: Label): Promise<Transaction[]> => {
  const q = label ? `?label=${label}` : '';
  return apiFetch(`/statements/${statementId}/transactions${q}`);
};

export const updateLabel = (id: number, label: Label): Promise<Transaction> =>
  apiFetch(`/transactions/${id}/label`, {
    method: 'PATCH',
    body: JSON.stringify({ label }),
  });
