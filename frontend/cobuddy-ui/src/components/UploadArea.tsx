import { useRef, useState } from 'react';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import { uploadStatement } from '../api/statements';
import styles from './UploadArea.module.css';

interface Props {
  onUploaded: (statementId: number) => void;
}

export function UploadArea({ onUploaded }: Props) {
  const qc = useQueryClient();
  const inputRef = useRef<HTMLInputElement>(null);
  const [dragging, setDragging] = useState(false);

  const { mutate, isPending, error } = useMutation({
    mutationFn: (file: File) => uploadStatement(file),
    onSuccess: (statement) => {
      qc.invalidateQueries({ queryKey: ['statements'] });
      onUploaded(statement.id);
    },
  });

  const handleFile = (file: File | undefined) => {
    if (!file) return;
    if (!file.name.endsWith('.pdf')) {
      alert('Please upload a PDF file.');
      return;
    }
    mutate(file);
  };

  return (
    <div
      className={`${styles.zone} ${dragging ? styles.dragging : ''} ${isPending ? styles.uploading : ''}`}
      onDragOver={(e) => { e.preventDefault(); setDragging(true); }}
      onDragLeave={() => setDragging(false)}
      onDrop={(e) => {
        e.preventDefault();
        setDragging(false);
        handleFile(e.dataTransfer.files[0]);
      }}
      onClick={() => inputRef.current?.click()}
    >
      <input
        ref={inputRef}
        type="file"
        accept=".pdf"
        style={{ display: 'none' }}
        onChange={(e) => handleFile(e.target.files?.[0])}
      />
      {isPending ? (
        <div className={styles.progress}>
          <div className={styles.spinner} />
          <span>Parsing PDF...</span>
        </div>
      ) : (
        <div className={styles.prompt}>
          <span className={styles.icon}>📄</span>
          <span>Drop your Amex PDF here, or click to browse</span>
        </div>
      )}
      {error && <div className={styles.error}>{(error as Error).message}</div>}
    </div>
  );
}
