import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useEffect, useState } from 'react';
import { getSummary } from '../api/summary';
import { updateBillPayer } from '../api/statements';
import type { PersonSummary } from '../types/models';
import styles from './SummaryPanel.module.css';

interface Props {
  statementId: number;
}

const fmt = (n: number) =>
  new Intl.NumberFormat('sv-SE', { minimumFractionDigits: 2 }).format(n);

function PersonCard({ p, color }: { p: PersonSummary; color: string }) {
  return (
    <div className={styles.card} style={{ borderTopColor: color }}>
      <h3 className={styles.name}>{p.name}</h3>
      <div className={styles.total} style={{ color }}>
        {fmt(p.grandTotal)} kr
      </div>
      <table className={styles.breakdown}>
        <tbody>
          <tr>
            <td>Own transactions</td>
            <td className={styles.right}>{fmt(p.ownTransactions)}</td>
          </tr>
          <tr>
            <td>Common share (50%)</td>
            <td className={styles.right}>{fmt(p.commonShare)}</td>
          </tr>
          <tr>
            <td>Own expenses</td>
            <td className={styles.right}>{fmt(p.manualOwn)}</td>
          </tr>
          <tr>
            <td>Common expenses (50%)</td>
            <td className={styles.right}>{fmt(p.manualCommonShare)}</td>
          </tr>
        </tbody>
      </table>
    </div>
  );
}

export function SummaryPanel({ statementId }: Props) {
  const queryClient = useQueryClient();
  const { data: summary, isLoading } = useQuery({
    queryKey: ['summary', statementId],
    queryFn: () => getSummary(statementId),
  });

  const [selectedPayer, setSelectedPayer] = useState<string>('');

  useEffect(() => {
    setSelectedPayer(summary?.billPayer ?? '');
  }, [summary?.billPayer]);

  const payerMutation = useMutation({
    mutationFn: (payer: string | null) => updateBillPayer(statementId, payer),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['summary', statementId] }),
  });

  if (isLoading) return <div className={styles.loading}>Loading summary...</div>;
  if (!summary) return null;

  return (
    <div className={styles.container}>
      <div className={styles.payerRow}>
        <label htmlFor="bill-payer">Who paid the bill?</label>
        <select
          id="bill-payer"
          value={selectedPayer}
          onChange={(e) => {
            setSelectedPayer(e.target.value);
            payerMutation.mutate(e.target.value || null);
          }}
        >
          <option value="">— not set —</option>
          <option value="Felicia">Felicia</option>
          <option value="David">David</option>
        </select>
      </div>
      <div className={styles.cards}>
        <PersonCard p={summary.david} color="#2563eb" />
        <PersonCard p={summary.felicia} color="#9333ea" />
      </div>
      <div className={styles.owes}>{summary.owesMessage}</div>
    </div>
  );
}
