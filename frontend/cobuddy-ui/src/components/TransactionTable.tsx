import { useState } from 'react';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { getTransactions, updateLabel } from '../api/transactions';
import type { Transaction, Label } from '../types/models';
import { LabelSelector } from './LabelSelector';
import styles from './TransactionTable.module.css';

interface Props {
  statementId: number;
}

const fmtAmount = (n: number) =>
  new Intl.NumberFormat('sv-SE', { minimumFractionDigits: 2 }).format(n);

export function TransactionTable({ statementId }: Props) {
  const qc = useQueryClient();
  const [search, setSearch] = useState('');
  const [filterLabel, setFilterLabel] = useState<Label | ''>('');
  const [collapsed, setCollapsed] = useState<Record<string, boolean>>({});

  const { data: transactions = [], isLoading } = useQuery({
    queryKey: ['transactions', statementId],
    queryFn: () => getTransactions(statementId),
  });

  const { mutate: patchLabel } = useMutation({
    mutationFn: ({ id, label }: { id: number; label: Label }) => updateLabel(id, label),
    onMutate: async ({ id, label }) => {
      await qc.cancelQueries({ queryKey: ['transactions', statementId] });
      const prev = qc.getQueryData<Transaction[]>(['transactions', statementId]);
      qc.setQueryData<Transaction[]>(['transactions', statementId], (old) =>
        old?.map((t) => (t.id === id ? { ...t, label } : t))
      );
      return { prev };
    },
    onError: (_err, _vars, ctx) => {
      if (ctx?.prev) qc.setQueryData(['transactions', statementId], ctx.prev);
    },
    onSettled: () => {
      qc.invalidateQueries({ queryKey: ['summary', statementId] });
    },
  });

  const filtered = transactions.filter((t) => {
    const matchSearch = t.description.toLowerCase().includes(search.toLowerCase());
    const matchLabel = filterLabel ? t.label === filterLabel : true;
    return matchSearch && matchLabel;
  });

  // Separate common from the rest
  const commonTxs = filtered.filter(t => t.label === 'Common');
  const personalTxs = filtered.filter(t => t.label !== 'Common');
  const personalSections = [...new Set(personalTxs.map((t) => t.cardHolderSection))];
  const commonTotal = commonTxs.reduce((s, t) => s + t.amountSek, 0);

  const renderTable = (txs: Transaction[]) => (
    <table className={styles.table}>
      <thead>
        <tr>
          <th>Date</th>
          <th>Description</th>
          <th className={styles.right}>Amount</th>
          <th>Label</th>
        </tr>
      </thead>
      <tbody>
        {txs.map((tx) => (
          <tr key={tx.id}>
            <td className={styles.date}>{tx.transactionDate}</td>
            <td>
              <span className={styles.desc}>{tx.description}</span>
              {tx.foreignCurrency && (
                <span className={styles.foreign}>
                  {tx.foreignCurrency} {tx.foreignAmount?.toFixed(2)}
                </span>
              )}
            </td>
            <td className={styles.right}>{fmtAmount(tx.amountSek)}</td>
            <td>
              <LabelSelector
                value={tx.label}
                onChange={(label) => patchLabel({ id: tx.id, label })}
              />
            </td>
          </tr>
        ))}
      </tbody>
    </table>
  );

  if (isLoading) return <div className={styles.loading}>Loading transactions...</div>;

  return (
    <div className={styles.container}>
      <div className={styles.toolbar}>
        <input
          className={styles.search}
          placeholder="Search descriptions..."
          value={search}
          onChange={(e) => setSearch(e.target.value)}
        />
        <select
          className={styles.select}
          value={filterLabel}
          onChange={(e) => setFilterLabel(e.target.value as Label | '')}
        >
          <option value="">All labels</option>
          <option value="David">David</option>
          <option value="Felicia">Felicia</option>
          <option value="Common">Common</option>
        </select>
        <span className={styles.count}>{filtered.length} transactions</span>
      </div>

      {commonTxs.length > 0 && (
        <div key="common" className={`${styles.section} ${styles.commonSection}`}>
          <div
            className={styles.sectionHeader}
            onClick={() => setCollapsed((c) => ({ ...c, common: !c['common'] }))}
          >
            <span className={styles.chevron}>{collapsed['common'] ? '▶' : '▼'}</span>
            <span className={styles.sectionName}>Common Expenses</span>
            <span className={styles.sectionTotal}>{fmtAmount(commonTotal)} kr total</span>
            <span className={styles.split}>each pays {fmtAmount(commonTotal / 2)} kr</span>
            <span className={styles.sectionCount}>({commonTxs.length})</span>
          </div>
          {!collapsed['common'] && renderTable(commonTxs)}
        </div>
      )}

      {personalSections.map((section) => {
        const sectionTxs = personalTxs.filter((t) => t.cardHolderSection === section);
        const isCollapsed = collapsed[section];
        const sectionTotal = sectionTxs.reduce((s, t) => s + t.amountSek, 0);

        return (
          <div key={section} className={styles.section}>
            <div
              className={styles.sectionHeader}
              onClick={() => setCollapsed((c) => ({ ...c, [section]: !c[section] }))}
            >
              <span className={styles.chevron}>{isCollapsed ? '▶' : '▼'}</span>
              <span className={styles.sectionName}>{section}</span>
              <span className={styles.sectionTotal}>{fmtAmount(sectionTotal)} kr</span>
              <span className={styles.sectionCount}>({sectionTxs.length})</span>
            </div>
            {!isCollapsed && renderTable(sectionTxs)}
          </div>
        );
      })}
    </div>
  );
}
