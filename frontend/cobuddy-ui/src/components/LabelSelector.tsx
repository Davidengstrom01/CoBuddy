import type { Label } from '../types/models';
import styles from './LabelSelector.module.css';

interface Props {
  value: Label;
  onChange: (label: Label) => void;
  disabled?: boolean;
}

const LABELS: Label[] = ['David', 'Felicia', 'Common'];

export function LabelSelector({ value, onChange, disabled }: Props) {
  return (
    <div className={styles.group}>
      {LABELS.map((l) => (
        <button
          key={l}
          disabled={disabled}
          className={`${styles.btn} ${styles[l.toLowerCase()]} ${value === l ? styles.active : ''}`}
          onClick={() => onChange(l)}
        >
          {l}
        </button>
      ))}
    </div>
  );
}
