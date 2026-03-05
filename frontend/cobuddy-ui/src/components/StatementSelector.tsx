import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { getStatements, deleteStatement } from '../api/statements';
import styles from './StatementSelector.module.css';

interface Props {
  selectedId: number | null;
  onSelect: (id: number | null) => void;
  onUploadNew: () => void;
}

export function StatementSelector({ selectedId, onSelect, onUploadNew }: Props) {
  const qc = useQueryClient();

  const { data: statements = [] } = useQuery({
    queryKey: ['statements'],
    queryFn: getStatements,
  });

  const deleteMutation = useMutation({
    mutationFn: (id: number) => deleteStatement(id),
    onSuccess: (_, deletedId) => {
      qc.invalidateQueries({ queryKey: ['statements'] });
      if (selectedId === deletedId) onSelect(null);
    },
  });

  return (
    <header className={styles.header}>
      <span className={styles.logo}>CoBuddy</span>

      <div className={styles.controls}>
        {statements.length > 0 && (
          <select
            className={styles.select}
            value={selectedId ?? ''}
            onChange={(e) => onSelect(e.target.value ? parseInt(e.target.value) : null)}
          >
            <option value="">Select statement...</option>
            {statements.map((s) => (
              <option key={s.id} value={s.id}>
                {s.fileName} ({new Date(s.uploadedAt).toLocaleDateString('sv-SE')})
              </option>
            ))}
          </select>
        )}

        {selectedId && (
          <button
            className={styles.deleteBtn}
            onClick={() => {
              if (confirm('Delete this statement and all its data?'))
                deleteMutation.mutate(selectedId);
            }}
          >
            Delete
          </button>
        )}

        <button className={styles.uploadBtn} onClick={onUploadNew}>
          + Upload PDF
        </button>
      </div>
    </header>
  );
}
