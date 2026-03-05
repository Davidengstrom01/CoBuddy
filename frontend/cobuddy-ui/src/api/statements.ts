import type { Statement } from '../types/models';
import { apiFetch } from './client';

export const getStatements = (): Promise<Statement[]> =>
  apiFetch('/statements');

export const getStatement = (id: number): Promise<Statement> =>
  apiFetch(`/statements/${id}`);

export const uploadStatement = async (file: File): Promise<Statement> => {
  const form = new FormData();
  form.append('file', file);
  const res = await fetch('/api/statements/upload', { method: 'POST', body: form });
  if (!res.ok) {
    const text = await res.text().catch(() => res.statusText);
    throw new Error(`Upload failed ${res.status}: ${text}`);
  }
  return res.json();
};

export const deleteStatement = (id: number): Promise<void> =>
  apiFetch(`/statements/${id}`, { method: 'DELETE' });

export const updateBillPayer = (id: number, payer: string | null): Promise<Statement> =>
  apiFetch(`/statements/${id}/payer`, {
    method: 'PATCH',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ billPayer: payer }),
  });
