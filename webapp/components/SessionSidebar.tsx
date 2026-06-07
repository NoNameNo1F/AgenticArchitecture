'use client';

import { useEffect, useState } from 'react';
import { History, RefreshCw, MessageSquare, Plus } from 'lucide-react';
import type { ChatSessionSummary } from '@/lib/types';
import { listSessions } from '@/lib/api';

interface Props {
  currentSessionId: string | null;
  onSelect: (sessionId: string) => void;
  onNewSession: () => void;
  refreshTrigger?: number;
}

function formatTime(iso: string): string {
  return new Date(iso).toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' });
}

export default function SessionSidebar({
  currentSessionId,
  onSelect,
  onNewSession,
  refreshTrigger,
}: Props) {
  const [sessions, setSessions] = useState<ChatSessionSummary[]>([]);
  const [loading, setLoading] = useState(true);

  async function load() {
    setLoading(true);
    try {
      const items = await listSessions(30);
      setSessions(items);
    } catch {
      // silently leave the existing list in place on error
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => { load(); }, [refreshTrigger]);

  return (
    <aside className="flex w-60 shrink-0 flex-col border-r border-border bg-card">
      {/* Header */}
      <div className="flex items-center justify-between border-b border-border px-3 py-3">
        <div className="flex items-center gap-1.5 text-xs font-semibold uppercase tracking-wider text-text-muted">
          <History size={13} />
          Sessions
        </div>
        <div className="flex items-center gap-1">
          <button
            type="button"
            onClick={onNewSession}
            className="rounded-btn p-1 text-text-muted hover:text-text-primary transition-colors"
            title="New session"
            data-testid="sidebar-new-session"
          >
            <Plus size={13} />
          </button>
          <button
            type="button"
            onClick={load}
            className="rounded-btn p-1 text-text-muted hover:text-text-primary transition-colors"
            title="Refresh"
          >
            <RefreshCw size={12} className={loading ? 'animate-spin' : ''} />
          </button>
        </div>
      </div>

      {/* Loading skeletons */}
      {loading && (
        <div className="flex flex-col gap-0">
          {[0, 1, 2].map((i) => (
            <div key={i} className="border-b border-border/50 px-3 py-2.5">
              <div className="h-2.5 w-3/4 animate-pulse rounded-tag bg-elevated" />
              <div className="mt-1.5 h-2 w-1/2 animate-pulse rounded-tag bg-elevated" />
            </div>
          ))}
        </div>
      )}

      {/* List */}
      {!loading && (
        <div className="flex-1 overflow-y-auto">
          {sessions.length === 0 && (
            <div className="flex flex-col items-center justify-center gap-2 px-4 py-8 text-text-muted">
              <MessageSquare size={24} strokeWidth={1.2} />
              <p className="text-xs">No conversations yet</p>
            </div>
          )}

          {sessions.map((s) => {
            const isClosed = s.closedAt !== null;
            return (
              <button
                key={s.id}
                type="button"
                onClick={() => onSelect(s.id)}
                data-testid="session-list-item"
                className={`w-full border-b border-border/50 px-3 py-2.5 text-left transition-colors hover:bg-elevated/60 ${
                  currentSessionId === s.id ? 'bg-elevated' : ''
                }`}
              >
                <div className="min-w-0">
                  <p className="truncate text-xs text-text-primary leading-snug">
                    {s.lastMessage ?? 'New conversation'}
                  </p>
                  <div className="mt-1 flex flex-wrap items-center gap-1">
                    <span
                      className={`rounded-tag px-1.5 py-0.5 text-[11px] font-medium ${
                        isClosed
                          ? 'bg-elevated text-text-muted/60'
                          : 'bg-accent-success/20 text-accent-success'
                      }`}
                    >
                      {isClosed ? 'closed' : 'open'}
                    </span>
                    <span className="rounded-tag bg-elevated px-1.5 py-0.5 text-[11px] text-text-muted">
                      {s.effort}
                    </span>
                    {s.modelName && (
                      <span className="truncate font-mono text-[11px] text-text-muted/60">
                        {s.modelName}
                      </span>
                    )}
                    <span className="ml-auto text-[11px] text-text-muted/60">
                      {formatTime(s.createdAt)}
                    </span>
                  </div>
                </div>
              </button>
            );
          })}
        </div>
      )}
    </aside>
  );
}
