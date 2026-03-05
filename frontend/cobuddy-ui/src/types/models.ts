export interface Statement {
  id: number;
  fileName: string;
  statementDate: string | null;
  primaryCardHolder: string;
  secondaryCardHolder: string;
  uploadedAt: string;
  billPayer: string | null;
}

export interface Transaction {
  id: number;
  statementId: number;
  transactionDate: string;
  processDate: string;
  description: string;
  amountSek: number;
  foreignCurrency: string | null;
  foreignAmount: number | null;
  exchangeRate: number | null;
  cardHolderSection: string;
  label: 'David' | 'Felicia' | 'Common';
}

export interface ManualExpense {
  id: number;
  statementId: number;
  description: string;
  amountSek: number;
  date: string;
  label: 'David' | 'Felicia' | 'Common';
  createdAt: string;
}

export interface PersonSummary {
  name: string;
  ownTransactions: number;
  commonShare: number;
  manualOwn: number;
  manualCommonShare: number;
  grandTotal: number;
}

export interface Summary {
  david: PersonSummary;
  felicia: PersonSummary;
  owesMessage: string;
  billPayer: string | null;
}

export type Label = 'David' | 'Felicia' | 'Common';
