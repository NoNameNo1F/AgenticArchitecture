'use client';

import { useState } from 'react';
import { Settings, Loader2, AlertTriangle, ChevronDown } from 'lucide-react';
import { patchSessionConfig } from '@/lib/api';
import type { EffortTier, ProviderResult, SessionConfigResponse } from '@/lib/types';

interface Props {
  sessionId: string;
  providerId: string | null;
  modelName: string | null;
  effort: EffortTier;
  providers: ProviderResult[];
  disabled: boolean;
  onConfigSaved: (config: SessionConfigResponse) => void;
}

type BarState = 'idle' | 'editing' | 'saving' | 'warning';

const EFFORT_TIERS: EffortTier[] = ['Low', 'Balanced', 'High'];

export default function SessionConfigBar({
  sessionId,
  providerId,
  modelName,
  effort,
  providers,
  disabled,
  onConfigSaved,
}: Props) {
  const [state, setState] = useState<BarState>('idle');
  const [draftProviderId, setDraftProviderId] = useState<string>(providerId ?? '');
  const [draftModel, setDraftModel] = useState<string>(modelName ?? '');
  const [draftEffort, setDraftEffort] = useState<EffortTier>(effort);
  const [warningMessage, setWarningMessage] = useState<string | null>(null);

  const activeProviders = providers.filter((p) => p.isActive);
  const currentProvider = providers.find((p) => p.id === providerId);

  function openPopover() {
    if (disabled || state === 'saving') return;
    setDraftProviderId(providerId ?? '');
    setDraftModel(modelName ?? '');
    setDraftEffort(effort);
    setState('editing');
  }

  function cancelEdit() {
    setState('idle');
    setWarningMessage(null);
  }

  async function saveConfig() {
    setState('saving');
    setWarningMessage(null);
    try {
      const result = await patchSessionConfig(sessionId, {
        providerId: draftProviderId || undefined,
        modelName: draftModel || undefined,
        effort: draftEffort,
      });
      onConfigSaved(result);
      setState('idle');
    } catch (err: unknown) {
      const status = (err as { status?: number }).status;
      if (status === 404) {
        setWarningMessage('Provider unavailable — falling back to platform default');
        setState('warning');
      } else {
        setWarningMessage('Failed to save configuration. Please try again.');
        setState('warning');
      }
    }
  }

  return (
    <div
      className={`relative border-b border-border bg-card transition-opacity ${disabled ? 'pointer-events-none opacity-50' : ''}`}
    >
      {/* Compact idle bar */}
      <div className="flex items-center gap-3 px-4 py-2 text-xs text-text-muted">
        <Settings size={13} className="shrink-0 text-accent" />

        <span className="font-medium text-text-primary">
          {currentProvider?.name ?? (providerId ? providerId : 'Default provider')}
        </span>

        {modelName && (
          <>
            <span className="text-border">·</span>
            <span className="font-mono">{modelName}</span>
          </>
        )}

        <span className="text-border">·</span>
        <span
          className={`rounded-tag px-1.5 py-0.5 text-[11px] font-medium ${
            effort === 'High'
              ? 'bg-accent/20 text-accent'
              : effort === 'Low'
              ? 'bg-elevated text-text-muted'
              : 'bg-accent-success/20 text-accent-success'
          }`}
        >
          {effort}
        </span>

        <button
          type="button"
          onClick={openPopover}
          className="ml-auto flex items-center gap-1 rounded-btn px-2 py-1 text-text-muted hover:bg-elevated hover:text-text-primary transition-colors"
          data-testid="config-bar-edit"
          aria-label="Edit session configuration"
        >
          <ChevronDown size={12} />
          Edit
        </button>
      </div>

      {/* Warning banner */}
      {state === 'warning' && warningMessage && (
        <div className="flex items-center gap-2 border-t border-accent-warning/30 bg-accent-warning/10 px-4 py-2 text-xs text-accent-warning">
          <AlertTriangle size={12} className="shrink-0" />
          <span>{warningMessage}</span>
          <button
            type="button"
            onClick={() => { setState('idle'); setWarningMessage(null); }}
            className="ml-auto text-accent-warning/70 hover:text-accent-warning transition-colors"
            aria-label="Dismiss warning"
          >
            ×
          </button>
        </div>
      )}

      {/* Edit popover */}
      {(state === 'editing' || state === 'saving') && (
        <div className="border-t border-border bg-elevated px-4 py-3">
          <div className="flex flex-wrap items-end gap-3">
            {/* Provider selector */}
            <div className="flex flex-col gap-1">
              <label htmlFor="config-provider-select" className="text-[11px] font-semibold uppercase tracking-wider text-text-muted">
                Provider
              </label>
              <select
                id="config-provider-select"
                value={draftProviderId}
                onChange={(e) => setDraftProviderId(e.target.value)}
                disabled={state === 'saving'}
                className="rounded-btn border border-border bg-card px-2 py-1.5 text-xs text-text-primary outline-none focus:border-accent/50 disabled:opacity-50 transition-colors"
                data-testid="config-provider-select"
              >
                <option value="">Platform default</option>
                {activeProviders.map((p) => (
                  <option key={p.id} value={p.id}>
                    {p.name}
                  </option>
                ))}
              </select>
            </div>

            {/* Model input */}
            <div className="flex flex-col gap-1">
              <label htmlFor="config-model-input" className="text-[11px] font-semibold uppercase tracking-wider text-text-muted">
                Model
              </label>
              <input
                id="config-model-input"
                type="text"
                value={draftModel}
                onChange={(e) => setDraftModel(e.target.value)}
                disabled={state === 'saving'}
                placeholder="e.g. claude-opus-4-5"
                className="rounded-btn border border-border bg-card px-2 py-1.5 text-xs text-text-primary placeholder:text-text-muted/50 outline-none focus:border-accent/50 disabled:opacity-50 transition-colors"
                data-testid="config-model-input"
              />
            </div>

            {/* Effort segmented control */}
            <div className="flex flex-col gap-1">
              <span className="text-[11px] font-semibold uppercase tracking-wider text-text-muted">
                Effort
              </span>
              <div className="flex rounded-btn border border-border overflow-hidden">
                {EFFORT_TIERS.map((tier) => (
                  <button
                    key={tier}
                    type="button"
                    disabled={state === 'saving'}
                    onClick={() => setDraftEffort(tier)}
                    className={`px-3 py-1.5 text-xs font-medium transition-colors disabled:opacity-50 ${
                      draftEffort === tier
                        ? 'bg-accent text-white'
                        : 'bg-card text-text-muted hover:bg-elevated hover:text-text-primary'
                    }`}
                    data-testid={`config-effort-${tier.toLowerCase()}`}
                  >
                    {tier}
                  </button>
                ))}
              </div>
            </div>

            {/* Action buttons */}
            <div className="flex items-center gap-2 ml-auto">
              <button
                type="button"
                onClick={cancelEdit}
                disabled={state === 'saving'}
                className="rounded-btn border border-border px-3 py-1.5 text-xs text-text-muted hover:bg-elevated hover:text-text-primary disabled:opacity-50 transition-colors"
              >
                Cancel
              </button>
              <button
                type="button"
                onClick={saveConfig}
                disabled={state === 'saving'}
                className="flex items-center gap-1.5 rounded-btn bg-accent px-3 py-1.5 text-xs font-medium text-white hover:bg-accent/80 disabled:opacity-50 disabled:cursor-not-allowed transition-colors"
                data-testid="config-save"
              >
                {state === 'saving' && <Loader2 size={11} className="animate-spin" />}
                {state === 'saving' ? 'Saving…' : 'Save'}
              </button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}
