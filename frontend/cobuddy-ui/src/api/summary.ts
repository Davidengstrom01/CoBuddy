import type { Summary } from '../types/models';
import { apiFetch } from './client';

export const getSummary = (statementId: number): Promise<Summary> =>
  apiFetch(`/statements/${statementId}/summary`);
