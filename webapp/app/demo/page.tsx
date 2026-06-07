'use client';

import { useCallback, useEffect, useRef, useState } from 'react';
import { Bot, PanelLeftClose, PanelLeftOpen, PanelRightClose, PanelRightOpen } from 'lucide-react';
import type {
  ConversationMessage,
  ProviderResult,
  SessionConfigResponse,
} from '@/lib/types';
import {
  createSession,
  getSessionDetail,
  sendMessage,
  openSseStream,
  getProviders,
} from '@/lib/api';
import ConversationView from '@/components/ConversationView';
import QueryInput from '@/components/QueryInput';
import SessionSidebar from '@/components/SessionSidebar';
import InfoPanel from '@/components/InfoPanel';
import SessionConfigBar from '@/components/SessionConfigBar';

// ── Page ─────────────────────────────────────────────────────────────────────

export default function DemoPage() {
  const [messages, setMessages] = useState<ConversationMessage[]>([]);
  const [isStreaming, setIsStreaming] = useState(false);
  const [sessionId, setSessionId] = useState<string | null>(null);
  const [sessionConfig, setSessionConfig] = useState<SessionConfigResponse>({
    providerId: null,
    modelName: null,
    effort: 'Balanced',
  });
  const [enabledTools, setEnabledTools] = useState<string[]>([]);
  const [providers, setProviders] = useState<ProviderResult[]>([]);
  const [sidebarOpen, setSidebarOpen] = useState(true);
  const [infoPanelOpen, setInfoPanelOpen] = useState(true);
  const [refreshTrigger, setRefreshTrigger] = useState(0);
  const abortRef = useRef<AbortController | null>(null);

  const hasDefaultProvider = providers.some((p) => p.isDefault);

  // Load providers once on mount
  useEffect(() => {
    getProviders()
      .then(setProviders)
      .catch(() => {});
  }, []);

  // ── SSE stream ──────────────────────────────────────────────────────────────

  function startSseStream(id: string, ctrl: AbortController) {
    openSseStream(
      id,
      (event) => {
        // Append activity events to the current assistant message
        setMessages((prev) => {
          const copy = [...prev];
          const last = copy[copy.length - 1];
          if (last?.role !== 'assistant') return prev;
          copy[copy.length - 1] = {
            ...last,
            activityEvents: [...(last.activityEvents ?? []), event],
          };
          return copy;
        });
      },
      ctrl.signal,
    ).catch((err) => {
      if ((err as Error).name === 'AbortError') return;
      // Mark last assistant message with streaming error indicator
      setMessages((prev) => {
        const copy = [...prev];
        const last = copy[copy.length - 1];
        if (last?.role === 'assistant' && last.isStreaming) {
          copy[copy.length - 1] = { ...last, isStreaming: false };
        }
        return copy;
      });
      setIsStreaming(false);
    });
  }

  // ── Stop ─────────────────────────────────────────────────────────────────────

  const stop = useCallback(() => {
    abortRef.current?.abort();
    setIsStreaming(false);
    setMessages((prev) => {
      const copy = [...prev];
      const last = copy[copy.length - 1];
      if (last?.role === 'assistant' && last.isStreaming) {
        copy[copy.length - 1] = { ...last, isStreaming: false };
      }
      return copy;
    });
  }, []);

  // ── Submit ────────────────────────────────────────────────────────────────────

  const submit = useCallback(async (text: string, files: File[]) => {
    if (isStreaming) return;

    setMessages((prev) => [...prev, { role: 'user', content: text }]);
    setMessages((prev) => [
      ...prev,
      { role: 'assistant', content: '', activityEvents: [], isStreaming: true },
    ]);
    setIsStreaming(true);

    const ctrl = new AbortController();
    abortRef.current = ctrl;

    try {
      let activeSessionId = sessionId;

      // Create session on first message
      if (!activeSessionId) {
        const detail = await createSession({});
        activeSessionId = detail.id;
        setSessionId(detail.id);
        setEnabledTools(detail.enabledTools);
        setSessionConfig({
          providerId: detail.providerId,
          modelName: detail.modelName,
          effort: detail.effort,
        });
      }

      // Open a fresh SSE stream for each message turn (the stream resolves after
      // activity.complete, so it must be re-opened per turn)
      startSseStream(activeSessionId, ctrl);

      // Send the message
      const response = await sendMessage(activeSessionId, text, files.length > 0 ? files : undefined);

      // Update assistant message with final content
      setMessages((prev) => {
        const copy = [...prev];
        const last = copy[copy.length - 1];
        if (last?.role === 'assistant') {
          copy[copy.length - 1] = {
            ...last,
            content: response.content,
            chosenPattern: response.chosenPattern ?? undefined,
            isStreaming: false,
          };
        }
        return copy;
      });
    } catch (err) {
      if ((err as Error).name !== 'AbortError') {
        setMessages((prev) => {
          const copy = [...prev];
          const last = copy[copy.length - 1];
          if (last?.role === 'assistant') {
            copy[copy.length - 1] = {
              ...last,
              content: `Error: ${(err as Error).message}`,
              isStreaming: false,
            };
          }
          return copy;
        });
      }
    } finally {
      setIsStreaming(false);
      setRefreshTrigger((n) => n + 1);
    }
  // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [isStreaming, sessionId]);

  // ── Load session from sidebar ────────────────────────────────────────────────

  async function handleSessionSelect(id: string) {
    // Abort any active stream
    abortRef.current?.abort();
    setIsStreaming(false);

    setSessionId(id);
    setMessages([]);

    try {
      const detail = await getSessionDetail(id);
      if (!detail) return;

      setSessionConfig({
        providerId: detail.providerId,
        modelName: detail.modelName,
        effort: detail.effort,
      });
      setEnabledTools(detail.enabledTools);

      const msgs: ConversationMessage[] = detail.turns.map((t) => ({
        role: t.role,
        content: t.content,
        chosenPattern: t.chosenPattern ?? undefined,
      }));
      setMessages(msgs);

      // Re-open SSE stream for this session
      const ctrl = new AbortController();
      abortRef.current = ctrl;
      startSseStream(id, ctrl);
    } catch {
      setSessionId(null);
    }
  }

  // ── New session ──────────────────────────────────────────────────────────────

  function handleNewSession() {
    abortRef.current?.abort();
    setSessionId(null);
    setMessages([]);
    setIsStreaming(false);
    setSessionConfig({ providerId: null, modelName: null, effort: 'Balanced' });
    setEnabledTools([]);
  }

  // ── Render ───────────────────────────────────────────────────────────────────

  return (
    <div className="flex h-screen flex-col overflow-hidden bg-page">
      {/* Topbar */}
      <header className="flex h-12 shrink-0 items-center justify-between border-b border-border bg-card px-4">
        <div className="flex items-center gap-2">
          <Bot size={18} className="text-accent" />
          <span className="text-sm font-semibold text-text-primary">AgentIntelligent</span>
          <span className="rounded-tag bg-elevated px-1.5 py-0.5 text-[11px] text-text-muted">
            Demo
          </span>
        </div>

        <div className="flex items-center gap-1">
          <button
            type="button"
            onClick={() => setSidebarOpen((v) => !v)}
            className="rounded-btn p-1.5 text-text-muted hover:text-text-primary transition-colors"
            title="Toggle session sidebar"
          >
            {sidebarOpen ? <PanelLeftClose size={16} /> : <PanelLeftOpen size={16} />}
          </button>
          <button
            type="button"
            onClick={() => setInfoPanelOpen((v) => !v)}
            className="rounded-btn p-1.5 text-text-muted hover:text-text-primary transition-colors"
            title="Toggle info panel"
          >
            {infoPanelOpen ? <PanelRightClose size={16} /> : <PanelRightOpen size={16} />}
          </button>
        </div>
      </header>

      {/* Main layout */}
      <div className="flex flex-1 overflow-hidden">
        {/* Left: session history */}
        {sidebarOpen && (
          <SessionSidebar
            currentSessionId={sessionId}
            onSelect={handleSessionSelect}
            onNewSession={handleNewSession}
            refreshTrigger={refreshTrigger}
          />
        )}

        {/* Center: conversation */}
        <main className="flex flex-1 flex-col overflow-hidden">
          {/* Session config bar — shown only when a session is active */}
          {sessionId && (
            <SessionConfigBar
              sessionId={sessionId}
              providerId={sessionConfig.providerId}
              modelName={sessionConfig.modelName}
              effort={sessionConfig.effort}
              providers={providers}
              disabled={isStreaming}
              onConfigSaved={(cfg) => setSessionConfig(cfg)}
            />
          )}

          <ConversationView messages={messages} isStreaming={isStreaming} />
          <QueryInput
            onSubmit={submit}
            onStop={stop}
            isStreaming={isStreaming}
            disabled={!hasDefaultProvider && providers.length > 0}
            disabledTooltip={!hasDefaultProvider && providers.length > 0 ? 'Configure a provider first' : undefined}
          />
        </main>

        {/* Right: provider + MCP info */}
        {infoPanelOpen && (
          <InfoPanel
            sessionId={sessionId}
            enabledTools={enabledTools}
            onToolsChanged={(tools) => {
              setEnabledTools(tools);
              setRefreshTrigger((n) => n + 1);
            }}
          />
        )}
      </div>
    </div>
  );
}
