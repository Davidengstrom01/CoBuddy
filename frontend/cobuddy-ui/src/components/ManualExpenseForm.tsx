import { useState } from 'react';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { getManualExpenses, addManualExpense, deleteManualExpense } from '../api/manualExpenses';
import type { Label } from '../types/models';
import { LabelSelector } from './LabelSelector';
import styles from './ManualExpenseForm.module.css';

interface Props {
  statementId: number;
}

const fmtAmount = (n: number) =>
  new Intl.NumberFormat('sv-SE', { minimumFractionDigits: 2 }).format(n);

export function ManualExpenseForm({ statementId }: Props) {
  const qc = useQueryClient();
  const [desc, setDesc] = useState('');
  const [amount, setAmount] = useState('');
  const [date, setDate] = useState(new Date().toISOString().slice(0, 10));
  const [label, setLabel] = useState<Label>('Common');

  const { data: expenses = [] } = useQuery({
    queryKey: ['manual-expenses', statementId],
    queryFn: () => getManualExpenses(statementId),
  });

  const addMutation = useMutation({
    mutationFn: () =>
      addManualExpense(statementId, {
        description: desc,
        amountSek: parseFloat(amount),
        date,
        label,
      }),
    onSuccess: () => {
      setDesc('');
      setAmount('');
      qc.invalidateQueries({ queryKey: ['manual-expenses', statementId] });
      qc.invalidateQueries({ queryKey: ['summary', statementId] });
    },
  });

  const deleteMutation = useMutation({
    mutationFn: (id: number) => deleteManualExpense(id),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['manual-expenses', statementId] });
      qc.invalidateQueries({ queryKey: ['summary', statementId] });
    },
  });

  const handleSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    if (!desc.trim() || !amount || isNaN(parseFloat(amount))) return;
    addMutation.mutate();
  };

  return (
    <div className={styles.container}>
      <h2 className={styles.heading}>Manual Expenses</h2>

      <form className={styles.form} onSubmit={handleSubmit}>
        <input
          className={styles.input}
          placeholder="Description"
          value={desc}
          onChange={(e) => setDesc(e.target.value)}
          required
        />
        <input
          className={styles.input}
          type="number"
          step="0.01"
          placeholder="Amount (SEK)"
          value={amount}
          onChange={(e) => setAmount(e.target.value)}
          required
        />
        <input
          className={styles.input}
          type="date"
          value={date}
          onChange={(e) => setDate(e.target.value)}
          required
        />
        <LabelSelector value={label} onChange={setLabel} />
        <button className={styles.btn} type="submit" disabled={addMutation.isPending}>
          {addMutation.isPending ? 'Adding...' : 'Add'}
        </button>
      </form>

      {expenses.length > 0 && (
        <table className={styles.table}>
          <thead>
            <tr>
              <th>Date</th>
              <th>Description</th>
              <th className={styles.right}>Amount</th>
              <th>Label</th>
              <th></th>
            </tr>
          </thead>
          <tbody>
            {expenses.map((e) => (
              <tr key={e.id}>
                <td className={styles.date}>{e.date}</td>
                <td>{e.description}</td>
                <td className={styles.right}>{fmtAmount(e.amountSek)}</td>
                <td>
                  <span className={`${styles.badge} ${styles[e.label.toLowerCase()]}`}>
                    {e.label}
                  </span>
                </td>
                <td>
                  <button
                    className={styles.delete}
                    onClick={() => deleteMutation.mutate(e.id)}
                    disabled={deleteMutation.isPending}
                  >
                    ×
                  </button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      )}

      {expenses.length === 0 && (
        <p className={styles.empty}>No manual expenses yet.</p>
      )}
    </div>
  );
}
