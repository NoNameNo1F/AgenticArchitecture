'use client';

import { useRef, useState } from 'react';
import { SendHorizonal, Square, Paperclip, X } from 'lucide-react';
import AttachmentChip from './AttachmentChip';

interface Props {
  onSubmit: (text: string, files: File[]) => void;
  onStop?: () => void;
  isStreaming: boolean;
  disabled?: boolean;
  disabledTooltip?: string;
}

const ACCEPTED_MIME = [
  'image/png',
  'image/jpeg',
  'image/webp',
  'text/plain',
  'text/csv',
  'application/json',
  'application/pdf',
];
const ACCEPTED_ACCEPT = ACCEPTED_MIME.join(',');

const IMAGE_TYPES = new Set(['image/png', 'image/jpeg', 'image/webp']);
const MAX_IMAGE_BYTES = 10 * 1024 * 1024;   // 10 MB
const MAX_DOC_BYTES = 20 * 1024 * 1024;     // 20 MB
const MAX_FILES = 5;

const SUGGESTIONS = [
  'Find all reasoning-related source files',
  'Explain how pattern selection works',
  'Build a plan to add a new MCP tool',
  'Review and improve the ReActReasoner',
];

export default function QueryInput({ onSubmit, onStop, isStreaming, disabled, disabledTooltip }: Props) {
  const [value, setValue] = useState('');
  const [pendingFiles, setPendingFiles] = useState<File[]>([]);
  const [fileError, setFileError] = useState<string | null>(null);
  const textareaRef = useRef<HTMLTextAreaElement>(null);
  const fileInputRef = useRef<HTMLInputElement>(null);

  function validateFile(file: File): string | null {
    if (!ACCEPTED_MIME.includes(file.type)) {
      return 'File type not supported. Allowed: PNG, JPG, WEBP, PDF, CSV, TXT, JSON.';
    }
    if (IMAGE_TYPES.has(file.type) && file.size > MAX_IMAGE_BYTES) {
      return 'Image files must be under 10 MB.';
    }
    if (!IMAGE_TYPES.has(file.type) && file.size > MAX_DOC_BYTES) {
      return 'Document files must be under 20 MB.';
    }
    return null;
  }

  function handleFileChange(e: React.ChangeEvent<HTMLInputElement>) {
    const selected = Array.from(e.target.files ?? []);
    if (selected.length === 0) return;

    // Reset input so same file can be re-selected after removal
    e.target.value = '';

    const remaining = MAX_FILES - pendingFiles.length;
    if (remaining <= 0) {
      setFileError(`Maximum ${MAX_FILES} files allowed.`);
      return;
    }

    const toAdd = selected.slice(0, remaining);
    if (selected.length > remaining) {
      setFileError(`Maximum ${MAX_FILES} files allowed. Only first ${remaining} file(s) added.`);
    } else {
      setFileError(null);
    }

    for (const file of toAdd) {
      const err = validateFile(file);
      if (err) {
        setFileError(err);
        return;
      }
    }

    setPendingFiles((prev) => [...prev, ...toAdd]);
    setFileError(null);
  }

  function removeFile(file: File) {
    setPendingFiles((prev) => prev.filter((f) => f !== file));
    setFileError(null);
  }

  function handleSubmit(e: React.FormEvent) {
    e.preventDefault();
    const q = value.trim();
    if (!q || isStreaming) return;
    onSubmit(q, pendingFiles);
    setValue('');
    setPendingFiles([]);
    setFileError(null);
    if (textareaRef.current) {
      textareaRef.current.style.height = 'auto';
    }
  }

  function handleKeyDown(e: React.KeyboardEvent<HTMLTextAreaElement>) {
    if (e.key === 'Enter' && !e.shiftKey) {
      e.preventDefault();
      handleSubmit(e as unknown as React.FormEvent);
    }
  }

  function handleInput(e: React.ChangeEvent<HTMLTextAreaElement>) {
    setValue(e.target.value);
    const el = e.target;
    el.style.height = 'auto';
    el.style.height = `${Math.min(el.scrollHeight, 180)}px`;
  }

  return (
    <div className="border-t border-border bg-page p-4">
      {/* Suggestion chips (only when empty) */}
      {!value && !isStreaming && pendingFiles.length === 0 && (
        <div className="mb-3 flex flex-wrap gap-1.5">
          {SUGGESTIONS.map((s) => (
            <button
              key={s}
              type="button"
              onClick={() => { setValue(s); textareaRef.current?.focus(); }}
              className="rounded-full border border-border px-2.5 py-1 text-xs font-normal text-text-muted hover:border-accent/40 hover:text-text-primary transition-colors"
            >
              {s}
            </button>
          ))}
        </div>
      )}

      {/* Attachment chips */}
      {pendingFiles.length > 0 && (
        <div className="mb-2 flex flex-wrap gap-1.5">
          {pendingFiles.map((file) => (
            <AttachmentChip key={`${file.name}-${file.size}`} file={file} onRemove={removeFile} />
          ))}
        </div>
      )}

      {/* File validation error */}
      {fileError && (
        <div
          className="mb-2 flex items-start justify-between gap-2 rounded-tag border border-accent-destructive/40 bg-accent-destructive/10 px-3 py-1.5 text-xs text-accent-destructive"
          data-testid="file-error"
        >
          <span>{fileError}</span>
          <button
            type="button"
            onClick={() => setFileError(null)}
            className="shrink-0 mt-0.5 hover:opacity-70 transition-opacity"
            aria-label="Dismiss error"
          >
            <X size={12} />
          </button>
        </div>
      )}

      {/* Hidden file input */}
      <input
        ref={fileInputRef}
        type="file"
        accept={ACCEPTED_ACCEPT}
        multiple
        className="hidden"
        data-testid="file-input"
        aria-label="Attach files"
        title="Attach files"
        onChange={handleFileChange}
      />

      <form onSubmit={handleSubmit} className="flex items-end gap-2">
        {/* Attach button */}
        <button
          type="button"
          disabled={disabled || isStreaming}
          onClick={() => fileInputRef.current?.click()}
          className="flex h-11 w-11 shrink-0 items-center justify-center rounded-btn border border-border text-text-muted hover:text-text-primary hover:border-accent/40 disabled:opacity-40 disabled:cursor-not-allowed transition-colors"
          title="Attach file"
          data-testid="attach-button"
        >
          <Paperclip size={16} />
        </button>

        <textarea
          ref={textareaRef}
          value={value}
          onChange={handleInput}
          onKeyDown={handleKeyDown}
          disabled={disabled}
          placeholder="Ask the agent anything… (Enter to send, Shift+Enter for newline)"
          rows={1}
          data-testid="query-input-textarea"
          className="flex-1 resize-none rounded-btn border border-border bg-elevated px-4 py-3 text-sm text-text-primary placeholder:text-text-muted/50 outline-none focus:border-accent/50 transition-colors disabled:opacity-50 min-h-[44px]"
        />

        {isStreaming ? (
          <button
            type="button"
            onClick={onStop}
            className="flex h-11 w-11 shrink-0 items-center justify-center rounded-btn bg-accent-destructive/80 text-white hover:bg-accent-destructive transition-colors"
            title="Stop"
          >
            <Square size={16} fill="currentColor" />
          </button>
        ) : (
          <button
            type="submit"
            disabled={!value.trim() || disabled}
            className="flex h-11 w-11 shrink-0 items-center justify-center rounded-btn bg-accent text-white hover:bg-accent/80 disabled:opacity-40 disabled:cursor-not-allowed transition-colors"
            title={disabled && disabledTooltip ? disabledTooltip : 'Send (Enter)'}
            data-testid="query-input-submit"
          >
            <SendHorizonal size={16} />
          </button>
        )}
      </form>
    </div>
  );
}
