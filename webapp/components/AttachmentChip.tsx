'use client';

import { X, FileText, Image } from 'lucide-react';

export interface AttachmentChipProps {
  file: File;
  onRemove: (file: File) => void;
}

function formatBytes(bytes: number): string {
  if (bytes < 1024) return `${bytes} B`;
  if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} KB`;
  return `${(bytes / (1024 * 1024)).toFixed(1)} MB`;
}

function truncateName(name: string, max = 20): string {
  if (name.length <= max) return name;
  const ext = name.lastIndexOf('.');
  if (ext > 0 && name.length - ext <= 6) {
    const stem = name.slice(0, max - (name.length - ext) - 1);
    return `${stem}…${name.slice(ext)}`;
  }
  return `${name.slice(0, max - 1)}…`;
}

const imageTypes = new Set(['image/png', 'image/jpeg', 'image/webp']);

export default function AttachmentChip({ file, onRemove }: AttachmentChipProps) {
  const isImage = imageTypes.has(file.type);

  return (
    <div className="inline-flex items-center gap-1 rounded-tag border border-border bg-elevated px-2 py-1 text-[11px] text-text-muted">
      {isImage ? <Image size={11} /> : <FileText size={11} />}
      <span className="max-w-[120px] truncate" title={file.name}>
        {truncateName(file.name)}
      </span>
      <span className="text-text-muted/60">{formatBytes(file.size)}</span>
      <button
        type="button"
        onClick={() => onRemove(file)}
        className="ml-0.5 rounded-full p-0.5 hover:bg-border hover:text-text-primary transition-colors"
        data-testid="attachment-chip-remove"
        aria-label={`Remove ${file.name}`}
      >
        <X size={10} />
      </button>
    </div>
  );
}
