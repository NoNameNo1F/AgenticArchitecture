/**
 * Unit tests for webapp/components/SessionConfigBar.tsx
 */

import React from 'react';
import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';

// Mock patchSessionConfig
jest.mock('@/lib/api', () => ({
  patchSessionConfig: jest.fn(),
}));

import SessionConfigBar from '@/components/SessionConfigBar';
import { patchSessionConfig } from '@/lib/api';
import type { ProviderResult, SessionConfigResponse } from '@/lib/types';

const mockPatch = patchSessionConfig as jest.Mock;

// ── Fixtures ──────────────────────────────────────────────────────────────────

const PROVIDER_ANTHROPIC: ProviderResult = {
  id: 'provider-1',
  name: 'Anthropic',
  providerType: 'Anthropic',
  modelId: 'claude-opus-4-5',
  apiKeyMasked: 'sk-****',
  baseUrl: null,
  isActive: true,
  isDefault: true,
  createdAt: '2026-01-01T00:00:00Z',
  updatedAt: '2026-01-01T00:00:00Z',
};

const PROVIDER_OPENAI: ProviderResult = {
  id: 'provider-2',
  name: 'OpenAI',
  providerType: 'OpenAI',
  modelId: 'gpt-4o',
  apiKeyMasked: 'sk-****',
  baseUrl: null,
  isActive: true,
  isDefault: false,
  createdAt: '2026-01-01T00:00:00Z',
  updatedAt: '2026-01-01T00:00:00Z',
};

const CONFIG_RESPONSE: SessionConfigResponse = {
  providerId: 'provider-1',
  modelName: 'claude-opus-4-5',
  effort: 'High',
};

// ── Helpers ───────────────────────────────────────────────────────────────────

function renderConfigBar(
  overrides: Partial<React.ComponentProps<typeof SessionConfigBar>> = {},
) {
  const defaults = {
    sessionId: 'sess-1',
    providerId: 'provider-1',
    modelName: 'claude-opus-4-5',
    effort: 'Balanced' as const,
    providers: [PROVIDER_ANTHROPIC, PROVIDER_OPENAI],
    disabled: false,
    onConfigSaved: jest.fn(),
  };
  return render(<SessionConfigBar {...defaults} {...overrides} />);
}

// ── Tests ─────────────────────────────────────────────────────────────────────

describe('SessionConfigBar', () => {
  beforeEach(() => {
    jest.clearAllMocks();
  });

  it('renders_CurrentConfig_InIdleState', () => {
    renderConfigBar({ effort: 'Balanced', modelName: 'claude-opus-4-5' });

    expect(screen.getByText('Anthropic')).toBeInTheDocument();
    expect(screen.getByText('claude-opus-4-5')).toBeInTheDocument();
    expect(screen.getByText('Balanced')).toBeInTheDocument();
  });

  it('renders_EditButton', () => {
    renderConfigBar();

    expect(screen.getByTestId('config-bar-edit')).toBeInTheDocument();
  });

  it('clickEdit_OpensPopover_WithFormControls', async () => {
    const user = userEvent.setup();
    renderConfigBar();

    await user.click(screen.getByTestId('config-bar-edit'));

    await waitFor(() => {
      expect(screen.getByTestId('config-provider-select')).toBeInTheDocument();
      expect(screen.getByTestId('config-model-input')).toBeInTheDocument();
      expect(screen.getByTestId('config-effort-low')).toBeInTheDocument();
      expect(screen.getByTestId('config-effort-balanced')).toBeInTheDocument();
      expect(screen.getByTestId('config-effort-high')).toBeInTheDocument();
    });
  });

  it('changeEffort_UpdatesSelection_ToHigh', async () => {
    const user = userEvent.setup();
    renderConfigBar({ effort: 'Balanced' });

    await user.click(screen.getByTestId('config-bar-edit'));
    await waitFor(() => screen.getByTestId('config-effort-high'));

    await user.click(screen.getByTestId('config-effort-high'));

    // High button should reflect selected state (bg-accent class)
    expect(screen.getByTestId('config-effort-high')).toHaveClass('bg-accent');
  });

  it('saveConfig_CallsPatchSessionConfig_WithDraftValues', async () => {
    const user = userEvent.setup();
    const onConfigSaved = jest.fn();
    mockPatch.mockResolvedValue(CONFIG_RESPONSE);

    renderConfigBar({ onConfigSaved });

    await user.click(screen.getByTestId('config-bar-edit'));
    await waitFor(() => screen.getByTestId('config-effort-high'));

    await user.click(screen.getByTestId('config-effort-high'));
    await user.click(screen.getByTestId('config-save'));

    await waitFor(() => {
      expect(mockPatch).toHaveBeenCalledWith(
        'sess-1',
        expect.objectContaining({ effort: 'High' }),
      );
    });
  });

  it('saveConfig_CallsOnConfigSaved_WithReturnedConfig', async () => {
    const user = userEvent.setup();
    const onConfigSaved = jest.fn();
    mockPatch.mockResolvedValue(CONFIG_RESPONSE);

    renderConfigBar({ onConfigSaved });

    await user.click(screen.getByTestId('config-bar-edit'));
    await waitFor(() => screen.getByTestId('config-save'));
    await user.click(screen.getByTestId('config-save'));

    await waitFor(() => {
      expect(onConfigSaved).toHaveBeenCalledWith(CONFIG_RESPONSE);
    });
  });

  it('saveConfig_WhenProvider404_ShowsWarningBanner', async () => {
    const user = userEvent.setup();
    const { ApiError } = await import('@/lib/api');
    mockPatch.mockRejectedValue(new ApiError(404, 'Provider not found'));

    renderConfigBar();

    await user.click(screen.getByTestId('config-bar-edit'));
    await waitFor(() => screen.getByTestId('config-save'));
    await user.click(screen.getByTestId('config-save'));

    await waitFor(() => {
      expect(screen.getByText(/Provider unavailable/i)).toBeInTheDocument();
    });
  });

  it('saveConfig_WhenOtherError_ShowsGenericWarningBanner', async () => {
    const user = userEvent.setup();
    const { ApiError } = await import('@/lib/api');
    mockPatch.mockRejectedValue(new ApiError(500, 'Internal Server Error'));

    renderConfigBar();

    await user.click(screen.getByTestId('config-bar-edit'));
    await waitFor(() => screen.getByTestId('config-save'));
    await user.click(screen.getByTestId('config-save'));

    await waitFor(() => {
      expect(screen.getByText(/Failed to save configuration/i)).toBeInTheDocument();
    });
  });

  it('cancelEdit_ClosesPopover', async () => {
    const user = userEvent.setup();
    renderConfigBar();

    await user.click(screen.getByTestId('config-bar-edit'));
    await waitFor(() => screen.getByTestId('config-save'));

    await user.click(screen.getByText('Cancel'));

    await waitFor(() => {
      expect(screen.queryByTestId('config-save')).not.toBeInTheDocument();
    });
  });

  it('disabled_True_PreventsSave', async () => {
    const user = userEvent.setup();
    const onConfigSaved = jest.fn();
    renderConfigBar({ disabled: true, onConfigSaved });

    // When disabled, the bar has pointer-events-none so the edit button is unreachable
    // We verify the bar has the opacity class indicating disabled
    const bar = screen.getByTestId('config-bar-edit').closest('div[class*="pointer-events-none"]');
    expect(bar).toBeInTheDocument();
  });

  it('popover_PopulatesProviderDropdown_WithActiveProviders', async () => {
    const user = userEvent.setup();
    renderConfigBar();

    await user.click(screen.getByTestId('config-bar-edit'));
    await waitFor(() => screen.getByTestId('config-provider-select'));

    const select = screen.getByTestId('config-provider-select') as HTMLSelectElement;
    const options = Array.from(select.options).map((o) => o.text);

    expect(options).toContain('Anthropic');
    expect(options).toContain('OpenAI');
  });
});
