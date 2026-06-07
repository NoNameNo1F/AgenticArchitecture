/**
 * Unit tests for webapp/components/InfoPanel.tsx
 *
 * getProviders, getMcpServers, and patchSessionTools are mocked.
 */

import React from 'react';
import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';

jest.mock('@/lib/api', () => ({
  getProviders: jest.fn(),
  getMcpServers: jest.fn(),
  patchSessionTools: jest.fn(),
}));

import InfoPanel from '@/components/InfoPanel';
import { getProviders, getMcpServers, patchSessionTools } from '@/lib/api';
import type { ProviderResult, McpServerInfo } from '@/lib/types';

const mockGetProviders = getProviders as jest.Mock;
const mockGetMcpServers = getMcpServers as jest.Mock;
const mockPatchSessionTools = patchSessionTools as jest.Mock;

// ── Fixtures ──────────────────────────────────────────────────────────────────

const PROVIDER: ProviderResult = {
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

const MCP_SERVER: McpServerInfo = {
  name: 'filesystem',
  toolCount: 2,
  tools: ['filesystem.read', 'filesystem.write'],
};

const MCP_SERVER_2: McpServerInfo = {
  name: 'web',
  toolCount: 1,
  tools: ['web.search'],
};

// ── Helpers ───────────────────────────────────────────────────────────────────

function renderInfoPanel(overrides: Partial<React.ComponentProps<typeof InfoPanel>> = {}) {
  const defaults = {
    sessionId: null,
    enabledTools: [],
    onToolsChanged: jest.fn(),
  };
  return render(<InfoPanel {...defaults} {...overrides} />);
}

async function expandServer(serverName: string) {
  const serverButton = screen.getByText(serverName).closest('button');
  if (!serverButton) throw new Error(`Server button for ${serverName} not found`);
  await userEvent.click(serverButton);
}

// ── Tests ─────────────────────────────────────────────────────────────────────

describe('InfoPanel', () => {
  beforeEach(() => {
    jest.clearAllMocks();
    mockGetProviders.mockResolvedValue([PROVIDER]);
    mockGetMcpServers.mockResolvedValue([MCP_SERVER]);
  });

  it('renders_ToolCheckboxes_ForEachMcpTool_WhenExpanded', async () => {
    renderInfoPanel({ sessionId: 'sess-1', enabledTools: [] });

    await waitFor(() => screen.getByText('filesystem'));
    await expandServer('filesystem');

    await waitFor(() => {
      expect(screen.getByTestId('tool-toggle-filesystem-read')).toBeInTheDocument();
      expect(screen.getByTestId('tool-toggle-filesystem-write')).toBeInTheDocument();
    });
  });

  it('renders_CheckedCheckbox_ForEnabledTool', async () => {
    renderInfoPanel({
      sessionId: 'sess-1',
      enabledTools: ['filesystem.read'],
    });

    await waitFor(() => screen.getByText('filesystem'));
    await expandServer('filesystem');

    await waitFor(() => {
      const checkbox = screen.getByTestId('tool-toggle-filesystem-read') as HTMLInputElement;
      expect(checkbox.checked).toBe(true);
    });
  });

  it('renders_UncheckedCheckbox_ForDisabledTool', async () => {
    renderInfoPanel({
      sessionId: 'sess-1',
      enabledTools: [],
    });

    await waitFor(() => screen.getByText('filesystem'));
    await expandServer('filesystem');

    await waitFor(() => {
      const checkbox = screen.getByTestId('tool-toggle-filesystem-read') as HTMLInputElement;
      expect(checkbox.checked).toBe(false);
    });
  });

  it('toggleTool_WhenSessionActive_CallsPatchSessionTools', async () => {
    mockPatchSessionTools.mockResolvedValue({ enabled: ['filesystem.read'] });

    renderInfoPanel({
      sessionId: 'sess-1',
      enabledTools: [],
    });

    await waitFor(() => screen.getByText('filesystem'));
    await expandServer('filesystem');

    await waitFor(() => screen.getByTestId('tool-toggle-filesystem-read'));
    await userEvent.click(screen.getByTestId('tool-toggle-filesystem-read'));

    await waitFor(() => {
      expect(mockPatchSessionTools).toHaveBeenCalledWith('sess-1', ['filesystem.read']);
    });
  });

  it('toggleTool_OnSuccess_CallsOnToolsChanged', async () => {
    const onToolsChanged = jest.fn();
    mockPatchSessionTools.mockResolvedValue({ enabled: ['filesystem.read'] });

    renderInfoPanel({
      sessionId: 'sess-1',
      enabledTools: [],
      onToolsChanged,
    });

    await waitFor(() => screen.getByText('filesystem'));
    await expandServer('filesystem');

    await waitFor(() => screen.getByTestId('tool-toggle-filesystem-read'));
    await userEvent.click(screen.getByTestId('tool-toggle-filesystem-read'));

    await waitFor(() => {
      expect(onToolsChanged).toHaveBeenCalledWith(['filesystem.read']);
    });
  });

  it('toggleTool_OnError_RevertsToOriginalState', async () => {
    const { ApiError } = await import('@/lib/api');
    mockPatchSessionTools.mockRejectedValue(new ApiError(500, 'Server error'));

    renderInfoPanel({
      sessionId: 'sess-1',
      enabledTools: ['filesystem.read'],
    });

    await waitFor(() => screen.getByText('filesystem'));
    await expandServer('filesystem');

    await waitFor(() => {
      const checkbox = screen.getByTestId('tool-toggle-filesystem-read') as HTMLInputElement;
      expect(checkbox.checked).toBe(true);
    });

    await userEvent.click(screen.getByTestId('tool-toggle-filesystem-read'));

    // After error, reverts to checked
    await waitFor(() => {
      const checkbox = screen.getByTestId('tool-toggle-filesystem-read') as HTMLInputElement;
      expect(checkbox.checked).toBe(true);
    });
  });

  it('noSession_CheckboxesDisabled', async () => {
    renderInfoPanel({ sessionId: null, enabledTools: [] });

    await waitFor(() => screen.getByText('filesystem'));
    await expandServer('filesystem');

    await waitFor(() => {
      const checkbox = screen.getByTestId('tool-toggle-filesystem-read') as HTMLInputElement;
      expect(checkbox.disabled).toBe(true);
    });
  });

  it('noSession_ShowsHintText_WhenToolsExist', async () => {
    renderInfoPanel({ sessionId: null, enabledTools: [] });

    await waitFor(() => {
      expect(screen.getByText('Start a session to configure tools')).toBeInTheDocument();
    });
  });

  it('renders_NoMcpServersMessage_WhenEmpty', async () => {
    mockGetMcpServers.mockResolvedValue([]);

    renderInfoPanel();

    await waitFor(() => {
      expect(screen.getByText('No MCP servers registered')).toBeInTheDocument();
    });
  });

  it('renders_DefaultProvider', async () => {
    renderInfoPanel();

    await waitFor(() => {
      expect(screen.getByText('Anthropic')).toBeInTheDocument();
    });
  });

  it('renders_NoDefaultWarning_WhenNoProviders', async () => {
    mockGetProviders.mockResolvedValue([]);

    renderInfoPanel();

    await waitFor(() => {
      expect(screen.getByText(/No LLM provider configured/i)).toBeInTheDocument();
    });
  });

  it('toggleTool_NoSession_DoesNotCallPatchSessionTools', async () => {
    renderInfoPanel({ sessionId: null, enabledTools: [] });

    await waitFor(() => screen.getByText('filesystem'));
    await expandServer('filesystem');

    await waitFor(() => screen.getByTestId('tool-toggle-filesystem-read'));

    const checkbox = screen.getByTestId('tool-toggle-filesystem-read') as HTMLInputElement;
    // Checkbox is disabled so clicking it shouldn't fire patchSessionTools
    // Verify the checkbox is disabled (cannot be clicked by user)
    expect(checkbox.disabled).toBe(true);
    expect(mockPatchSessionTools).not.toHaveBeenCalled();
  });

  it('renders_MultipleServers', async () => {
    mockGetMcpServers.mockResolvedValue([MCP_SERVER, MCP_SERVER_2]);

    renderInfoPanel({ sessionId: 'sess-1', enabledTools: [] });

    await waitFor(() => {
      expect(screen.getByText('filesystem')).toBeInTheDocument();
      expect(screen.getByText('web')).toBeInTheDocument();
    });
  });
});
