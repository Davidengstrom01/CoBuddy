import { useEffect, useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { StatementSelector } from './components/StatementSelector';
import { SummaryPanel } from './components/SummaryPanel';
import { ManualExpenseForm } from './components/ManualExpenseForm';
import { TransactionTable } from './components/TransactionTable';
import { UploadArea } from './components/UploadArea';
import { getStatements } from './api/statements';
import type { Statement } from './types/models';
import styles from './App.module.css';

export default function App() {
  const [selectedId, setSelectedId] = useState<number | null>(null);
  const [showUpload, setShowUpload] = useState(false);

  const { data: statements = [] } = useQuery<Statement[]>({
    queryKey: ['statements'],
    queryFn: getStatements,
  });

  // Auto-select first statement on load
  useEffect(() => {
    if (selectedId === null && statements.length > 0) {
      setSelectedId(statements[0].id);
    }
  }, [statements, selectedId]);

  const handleUploaded = (id: number) => {
    setSelectedId(id);
    setShowUpload(false);
  };

  const showMain = selectedId !== null && !showUpload;

  return (
    <div className={styles.app}>
      <StatementSelector
        selectedId={selectedId}
        onSelect={(id) => { setSelectedId(id); setShowUpload(false); }}
        onUploadNew={() => setShowUpload(true)}
      />

      <main className={styles.main}>
        {(showUpload || statements.length === 0) ? (
          <div className={styles.uploadWrapper}>
            <h1 className={styles.welcome}>
              {statements.length === 0 ? 'Welcome to CoBuddy' : 'Upload a new statement'}
            </h1>
            <p className={styles.subtitle}>
              Upload your Swedish Amex PDF to get started.
            </p>
            <UploadArea onUploaded={handleUploaded} />
          </div>
        ) : showMain ? (
          <>
            <SummaryPanel statementId={selectedId!} />
            <ManualExpenseForm statementId={selectedId!} />
            <TransactionTable statementId={selectedId!} />
          </>
        ) : (
          <div className={styles.hint}>Select a statement above or upload a new one.</div>
        )}
      </main>
    </div>
  );
}
