'use client';

import { useEffect, useState } from 'react';
import { Cpu, Wrench, ChevronDown, ChevronRight, Plus, Trash2, Star, X, Loader2 } from 'lucide-react';
import type { ProviderResult, McpServerInfo, AddProviderRequest } from '@/lib/types';
import {
  getProviders,
  getMcpServers,
  patchSessionTools,
  addProvider,
  setDefaultProvider,
  deleteProvider,
  addMcpServer,
  deleteMcpServer,
} from '@/lib/api';

const PROVIDER_TYPES = ['Anthropic', 'OpenAI', 'Gemini', 'Zhipu', 'Ollama'];

interface Props {
  sessionId: string | null;
  enabledTools: string[];
  onToolsChanged: (enabled: string[]) => void;
}

// ── Shared input component ────────────────────────────────────────────────────

function Field({
  label,
  children,
}: {
  label: string;
  children: React.ReactNode;
}) {
  return (
    <div>
      <label className="mb-0.5 block text-[10px] text-text-muted">{label}</label>
      {children}
    </div>
  );
}

const inputCls =
  'w-full rounded-btn border border-border bg-page px-2 py-1 text-[11px] text-text-primary ' +
  'placeholder:text-text-muted/50 focus:border-accent focus:outline-none';

// ── Main component ────────────────────────────────────────────────────────────

export default function InfoPanel({ sessionId, enabledTools, onToolsChanged }: Props) {
  const [providers, setProviders] = useState<ProviderResult[]>([]);
  const [providersLoaded, setProvidersLoaded] = useState(false);
  const [mcpServers, setMcpServers] = useState<McpServerInfo[]>([]);
  const [showTools, setShowTools] = useState<Record<string, boolean>>({});
  const [localEnabled, setLocalEnabled] = useState<string[]>(enabledTools);

  // Provider form
  const [showAddProvider, setShowAddProvider] = useState(false);
  const [providerForm, setProviderForm] = useState<AddProviderRequest>({
    name: '',
    providerType: 'Anthropic',
    apiKey: '',
    modelId: '',
    baseUrl: '',
    isDefault: false,
  });
  const [providerSaving, setProviderSaving] = useState(false);
  const [providerError, setProviderError] = useState<string | null>(null);

  // MCP form
  const [showAddMcp, setShowAddMcp] = useState(false);
  const [mcpForm, setMcpForm] = useState({ name: '', command: 'npx', args: '' });
  const [mcpSaving, setMcpSaving] = useState(false);
  const [mcpError, setMcpError] = useState<string | null>(null);

  useEffect(() => {
    setLocalEnabled(enabledTools);
  }, [enabledTools]);

  function loadAll() {
    getProviders()
      .then((data) => {
        setProviders(data);
        setProvidersLoaded(true);
      })
      .catch(() => {
        setProvidersLoaded(true);
      });
    getMcpServers()
      .then(setMcpServers)
      .catch(() => {});
  }

  useEffect(() => {
    loadAll();
  // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  const noDefaultConfigured = providersLoaded && !providers.some((p) => p.isDefault);

  // ── Tool toggle ──────────────────────────────────────────────────────────────

  async function handleToolToggle(toolName: string, checked: boolean) {
    const previous = localEnabled;
    const next = checked
      ? [...localEnabled, toolName]
      : localEnabled.filter((t) => t !== toolName);
    setLocalEnabled(next);
    if (!sessionId) return;
    try {
      const result = await patchSessionTools(sessionId, next);
      onToolsChanged(result.enabled);
      setLocalEnabled(result.enabled);
    } catch {
      setLocalEnabled(previous);
    }
  }

  // ── Provider actions ──────────────────────────────────────────────────────────

  async function handleSetDefault(id: string) {
    try {
      await setDefaultProvider(id);
      loadAll();
    } catch { /* ignore */ }
  }

  async function handleDeleteProvider(id: string) {
    try {
      await deleteProvider(id);
      loadAll();
    } catch { /* ignore */ }
  }

  async function handleAddProvider(e: React.FormEvent) {
    e.preventDefault();
    setProviderSaving(true);
    setProviderError(null);
    try {
      await addProvider({
        ...providerForm,
        apiKey: providerForm.apiKey || undefined,
        modelId: providerForm.modelId || undefined,
        baseUrl: providerForm.baseUrl || undefined,
      });
      setShowAddProvider(false);
      setProviderForm({ name: '', providerType: 'Anthropic', apiKey: '', modelId: '', baseUrl: '', isDefault: false });
      loadAll();
    } catch (err: unknown) {
      setProviderError((err as Error).message ?? 'Failed to add provider');
    } finally {
      setProviderSaving(false);
    }
  }

  // ── MCP actions ───────────────────────────────────────────────────────────────

  async function handleDeleteMcp(name: string) {
    try {
      await deleteMcpServer(name);
      loadAll();
    } catch { /* ignore */ }
  }

  async function handleAddMcp(e: React.FormEvent) {
    e.preventDefault();
    setMcpSaving(true);
    setMcpError(null);
    try {
      const args = mcpForm.args.trim().split(/\s+/).filter(Boolean);
      await addMcpServer({ name: mcpForm.name, command: mcpForm.command, args });
      setShowAddMcp(false);
      setMcpForm({ name: '', command: 'npx', args: '' });
      loadAll();
    } catch (err: unknown) {
      setMcpError((err as Error).message ?? 'Failed to register server');
    } finally {
      setMcpSaving(false);
    }
  }

  const allTools = mcpServers.flatMap((srv) => srv.tools);

  // ── Render ────────────────────────────────────────────────────────────────────

  return (
    <aside className="flex w-64 shrink-0 flex-col gap-4 overflow-y-auto border-l border-border bg-card p-3">

      {/* No-provider warning */}
      {noDefaultConfigured && (
        <div className="rounded-card border border-amber-800/60 bg-amber-950/40 px-3 py-2">
          <p className="text-[11px] font-medium text-amber-400">
            ⚠ No default provider. Add one below.
          </p>
        </div>
      )}

      {/* ── Provider section ─────────────────────────────────────────────── */}
      <section>
        {/* Section header */}
        <div className="mb-2 flex items-center justify-between">
          <div className="flex items-center gap-1.5 text-[11px] font-semibold uppercase tracking-wider text-text-muted">
            <Cpu size={11} />
            Provider
          </div>
          <button
            type="button"
            onClick={() => { setShowAddProvider((v) => !v); setProviderError(null); }}
            className="rounded-btn p-0.5 text-text-muted transition-colors hover:text-accent"
            title={showAddProvider ? 'Cancel' : 'Add provider'}
          >
            {showAddProvider ? <X size={12} /> : <Plus size={12} />}
          </button>
        </div>

        {/* Add provider form */}
        {showAddProvider && (
          <form
            onSubmit={handleAddProvider}
            className="mb-3 space-y-2 rounded-card border border-border bg-elevated p-2"
          >
            <Field label="Name">
              <input
                className={inputCls}
                required
                value={providerForm.name}
                onChange={(e) => setProviderForm((f) => ({ ...f, name: e.target.value }))}
                placeholder="My Anthropic"
              />
            </Field>

            <Field label="Type">
              <select
                id="provider-type-select"
                title="Provider type"
                className={inputCls}
                value={providerForm.providerType}
                onChange={(e) => setProviderForm((f) => ({ ...f, providerType: e.target.value }))}
              >
                {PROVIDER_TYPES.map((t) => <option key={t}>{t}</option>)}
              </select>
            </Field>

            <Field label="API Key">
              <input
                className={inputCls}
                type="password"
                value={providerForm.apiKey}
                onChange={(e) => setProviderForm((f) => ({ ...f, apiKey: e.target.value }))}
                placeholder="sk-ant-…"
              />
            </Field>

            <Field label="Model ID (optional)">
              <input
                className={inputCls}
                value={providerForm.modelId}
                onChange={(e) => setProviderForm((f) => ({ ...f, modelId: e.target.value }))}
                placeholder="e.g. claude-sonnet-4-6"
              />
            </Field>

            <Field label="Base URL (optional)">
              <input
                className={inputCls}
                value={providerForm.baseUrl}
                onChange={(e) => setProviderForm((f) => ({ ...f, baseUrl: e.target.value }))}
                placeholder="auto"
              />
            </Field>

            <label className="flex cursor-pointer items-center gap-2">
              <input
                type="checkbox"
                checked={providerForm.isDefault}
                onChange={(e) => setProviderForm((f) => ({ ...f, isDefault: e.target.checked }))}
                className="h-3 w-3 rounded-tag accent-accent"
              />
              <span className="text-[11px] text-text-muted">Set as default</span>
            </label>

            {providerError && (
              <p className="text-[11px] text-accent-destructive">{providerError}</p>
            )}

            <div className="flex gap-1.5 pt-0.5">
              <button
                type="submit"
                disabled={providerSaving}
                className="flex flex-1 items-center justify-center gap-1 rounded-btn bg-accent px-2 py-1 text-[11px] font-medium text-white disabled:opacity-50"
              >
                {providerSaving && <Loader2 size={10} className="animate-spin" />}
                Add
              </button>
              <button
                type="button"
                onClick={() => setShowAddProvider(false)}
                className="rounded-btn border border-border px-2 py-1 text-[11px] text-text-muted hover:text-text-primary"
              >
                Cancel
              </button>
            </div>
          </form>
        )}

        {/* Provider list */}
        {!providersLoaded && (
          <p className="text-xs text-text-muted">Loading…</p>
        )}
        {providersLoaded && providers.length === 0 && !showAddProvider && (
          <p className="text-xs text-text-muted">None configured</p>
        )}

        <div className="space-y-1.5">
          {providers.map((p) => (
            <div key={p.id} className="rounded-card border border-border bg-elevated px-3 py-2">
              <div className="flex items-start justify-between gap-1">
                <div className="min-w-0">
                  <p className="truncate text-xs font-semibold text-text-primary">{p.name}</p>
                  <p className="mt-0.5 text-[11px] text-text-muted">{p.providerType}</p>
                  <p className="mt-0.5 truncate font-mono text-[11px] text-text-muted/60">{p.modelId}</p>
                  <div className="mt-1.5 flex flex-wrap gap-1">
                    {p.isDefault && (
                      <span className="rounded-full bg-accent-success/20 px-2 py-0.5 text-[11px] font-medium text-accent-success">
                        default
                      </span>
                    )}
                    {p.isActive && (
                      <span className="rounded-full bg-accent/20 px-2 py-0.5 text-[11px] font-medium text-accent">
                        active
                      </span>
                    )}
                  </div>
                </div>

                {/* Per-provider actions */}
                <div className="flex shrink-0 flex-col gap-1">
                  {!p.isDefault && (
                    <button
                      type="button"
                      onClick={() => handleSetDefault(p.id)}
                      className="rounded-btn p-1 text-text-muted transition-colors hover:text-accent-success"
                      title="Set as default"
                      data-testid={`provider-set-default-${p.id}`}
                    >
                      <Star size={11} />
                    </button>
                  )}
                  <button
                    type="button"
                    onClick={() => handleDeleteProvider(p.id)}
                    className="rounded-btn p-1 text-text-muted transition-colors hover:text-accent-destructive"
                    title="Delete provider"
                    data-testid={`provider-delete-${p.id}`}
                  >
                    <Trash2 size={11} />
                  </button>
                </div>
              </div>
            </div>
          ))}
        </div>
      </section>

      {/* ── MCP Tools section ─────────────────────────────────────────────── */}
      <section>
        {/* Section header */}
        <div className="mb-2 flex items-center justify-between">
          <div className="flex items-center gap-1.5 text-[11px] font-semibold uppercase tracking-wider text-text-muted">
            <Wrench size={11} />
            MCP Tools
          </div>
          <button
            type="button"
            onClick={() => { setShowAddMcp((v) => !v); setMcpError(null); }}
            className="rounded-btn p-0.5 text-text-muted transition-colors hover:text-accent"
            title={showAddMcp ? 'Cancel' : 'Add MCP server'}
          >
            {showAddMcp ? <X size={12} /> : <Plus size={12} />}
          </button>
        </div>

        {/* Add MCP form */}
        {showAddMcp && (
          <form
            onSubmit={handleAddMcp}
            className="mb-3 space-y-2 rounded-card border border-border bg-elevated p-2"
          >
            <Field label="Name">
              <input
                className={inputCls}
                required
                value={mcpForm.name}
                onChange={(e) => setMcpForm((f) => ({ ...f, name: e.target.value }))}
                placeholder="filesystem"
              />
            </Field>

            <Field label="Command">
              <input
                className={inputCls}
                required
                value={mcpForm.command}
                onChange={(e) => setMcpForm((f) => ({ ...f, command: e.target.value }))}
                placeholder="npx"
              />
            </Field>

            <Field label="Args (space-separated)">
              <textarea
                className={`${inputCls} resize-none font-mono`}
                rows={2}
                value={mcpForm.args}
                onChange={(e) => setMcpForm((f) => ({ ...f, args: e.target.value }))}
                placeholder="-y @modelcontextprotocol/server-filesystem /path"
              />
            </Field>

            {mcpError && (
              <p className="text-[11px] text-accent-destructive">{mcpError}</p>
            )}

            <div className="flex gap-1.5 pt-0.5">
              <button
                type="submit"
                disabled={mcpSaving}
                className="flex flex-1 items-center justify-center gap-1 rounded-btn bg-accent px-2 py-1 text-[11px] font-medium text-white disabled:opacity-50"
              >
                {mcpSaving && <Loader2 size={10} className="animate-spin" />}
                Register
              </button>
              <button
                type="button"
                onClick={() => setShowAddMcp(false)}
                className="rounded-btn border border-border px-2 py-1 text-[11px] text-text-muted hover:text-text-primary"
              >
                Cancel
              </button>
            </div>
          </form>
        )}

        {!sessionId && allTools.length > 0 && (
          <p className="mb-2 text-[11px] italic text-text-muted/60">
            Start a session to configure tools
          </p>
        )}

        {mcpServers.length === 0 && !showAddMcp && (
          <p className="text-xs text-text-muted">No MCP servers registered</p>
        )}

        {mcpServers.map((srv) => (
          <div key={srv.name} className="mb-2 rounded-card border border-border bg-elevated">
            <div className="flex items-center">
              <button
                type="button"
                onClick={() => setShowTools((p) => ({ ...p, [srv.name]: !p[srv.name] }))}
                className="flex min-w-0 flex-1 items-center justify-between px-3 py-2 text-left"
              >
                <div className="min-w-0">
                  <p className="truncate text-xs font-semibold text-text-primary">{srv.name}</p>
                  <p className="text-[11px] text-text-muted">
                    {srv.toolCount} tool{srv.toolCount !== 1 ? 's' : ''}
                  </p>
                </div>
                {showTools[srv.name]
                  ? <ChevronDown size={12} className="ml-1 shrink-0 text-text-muted" />
                  : <ChevronRight size={12} className="ml-1 shrink-0 text-text-muted" />}
              </button>

              <button
                type="button"
                onClick={() => handleDeleteMcp(srv.name)}
                className="mr-2 shrink-0 rounded-btn p-1 text-text-muted transition-colors hover:text-accent-destructive"
                title="Remove MCP server"
                data-testid={`mcp-remove-${srv.name}`}
              >
                <Trash2 size={11} />
              </button>
            </div>

            {showTools[srv.name] && (
              <div className="border-t border-border px-3 pb-2 pt-1.5">
                {srv.tools.map((toolName) => {
                  const isEnabled = localEnabled.includes(toolName);
                  const kebabName = toolName.replace(/[^a-zA-Z0-9]/g, '-');
                  return (
                    <label
                      key={toolName}
                      className="flex cursor-pointer items-center gap-2 py-0.5"
                      title={!sessionId ? 'Start a session to configure tools' : undefined}
                    >
                      <input
                        type="checkbox"
                        checked={isEnabled}
                        disabled={!sessionId}
                        onChange={(e) => handleToolToggle(toolName, e.target.checked)}
                        className="h-3 w-3 rounded-tag accent-accent disabled:cursor-not-allowed"
                        data-testid={`tool-toggle-${kebabName}`}
                      />
                      <span className="font-mono text-[11px] text-text-muted">{toolName}</span>
                    </label>
                  );
                })}
              </div>
            )}
          </div>
        ))}
      </section>
    </aside>
  );
}
