/**
 * Unit tests for webapp/components/SessionSidebar.tsx
 *
 * listSessions is mocked so no network calls are made.
 */

import React from 'react';
import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';

// Mock lib/api before importing the component
jest.mock('@/lib/api', () => ({
  listSessions: jest.fn(),
}));

import SessionSidebar from '@/components/SessionSidebar';
import { listSessions } from '@/lib/api';
import type { ChatSessionSummary } from '@/lib/types';

const mockListSessions = listSessions as jest.Mock;

// ── Fixtures ──────────────────────────────────────────────────────────────────

const SESSION_A: ChatSessionSummary = {
  id: 'sess-a',
  createdAt: '2026-06-06T09:00:00Z',
  closedAt: null,
  turnCount: 1,
  lastMessage: 'Hello from session A',
  effort: 'Balanced',
  modelName: 'claude-opus-4-5',
};

const SESSION_B: ChatSessionSummary = {
  id: 'sess-b',
  createdAt: '2026-06-06T08:00:00Z',
  closedAt: '2026-06-06T08:30:00Z',
  turnCount: 3,
  lastMessage: 'Session B closed',
  effort: 'Low',
  modelName: null,
};

// ── Helpers ───────────────────────────────────────────────────────────────────

function renderSidebar(overrides: Partial<React.ComponentProps<typeof SessionSidebar>> = {}) {
  const defaults = {
    currentSessionId: null,
    onSelect: jest.fn(),
    onNewSession: jest.fn(),
  };
  return render(<SessionSidebar {...defaults} {...overrides} />);
}

// ── Tests ─────────────────────────────────────────────────────────────────────

describe('SessionSidebar', () => {
  beforeEach(() => {
    jest.clearAllMocks();
  });

  it('renders_EmptyState_WhenNoSessions', async () => {
    mockListSessions.mockResolvedValue([]);

    renderSidebar();

    await waitFor(() => {
      expect(screen.getByText('No conversations yet')).toBeInTheDocument();
    });
  });

  it('renders_SessionList_FromListSessions', async () => {
    mockListSessions.mockResolvedValue([SESSION_A, SESSION_B]);

    renderSidebar();

    await waitFor(() => {
      expect(screen.getByText('Hello from session A')).toBeInTheDocument();
      expect(screen.getByText('Session B closed')).toBeInTheDocument();
    });
  });

  it('renders_SessionEffortBadge', async () => {
    mockListSessions.mockResolvedValue([SESSION_A]);

    renderSidebar();

    await waitFor(() => {
      expect(screen.getByText('Balanced')).toBeInTheDocument();
    });
  });

  it('renders_SessionModelName_WhenPresent', async () => {
    mockListSessions.mockResolvedValue([SESSION_A]);

    renderSidebar();

    await waitFor(() => {
      expect(screen.getByText('claude-opus-4-5')).toBeInTheDocument();
    });
  });

  it('plusButton_CallsOnNewSession', async () => {
    const user = userEvent.setup();
    const onNewSession = jest.fn();
    mockListSessions.mockResolvedValue([]);

    renderSidebar({ onNewSession });

    const newButton = screen.getByTestId('sidebar-new-session');
    await user.click(newButton);

    expect(onNewSession).toHaveBeenCalledTimes(1);
  });

  it('clickSession_CallsOnSelect_WithCorrectId', async () => {
    const user = userEvent.setup();
    const onSelect = jest.fn();
    mockListSessions.mockResolvedValue([SESSION_A, SESSION_B]);

    renderSidebar({ onSelect });

    await waitFor(() => {
      expect(screen.getByText('Hello from session A')).toBeInTheDocument();
    });

    await user.click(screen.getByText('Hello from session A'));

    expect(onSelect).toHaveBeenCalledWith('sess-a');
  });

  it('clickSecondSession_CallsOnSelect_WithSecondId', async () => {
    const user = userEvent.setup();
    const onSelect = jest.fn();
    mockListSessions.mockResolvedValue([SESSION_A, SESSION_B]);

    renderSidebar({ onSelect });

    await waitFor(() => {
      expect(screen.getByText('Session B closed')).toBeInTheDocument();
    });

    await user.click(screen.getByText('Session B closed'));

    expect(onSelect).toHaveBeenCalledWith('sess-b');
  });

  it('currentSession_HasHighlightedStyle', async () => {
    mockListSessions.mockResolvedValue([SESSION_A, SESSION_B]);

    renderSidebar({ currentSessionId: 'sess-a' });

    await waitFor(() => {
      screen.getByText('Hello from session A');
    });

    // The button for sess-a should have the active bg class
    const sessionAButton = screen.getByText('Hello from session A').closest('button');
    expect(sessionAButton).toHaveClass('bg-elevated');
  });

  it('renders_ClosedBadge_ForClosedSession', async () => {
    mockListSessions.mockResolvedValue([SESSION_B]);

    renderSidebar();

    await waitFor(() => {
      expect(screen.getByText('closed')).toBeInTheDocument();
    });
  });

  it('renders_OpenBadge_ForOpenSession', async () => {
    mockListSessions.mockResolvedValue([SESSION_A]);

    renderSidebar();

    await waitFor(() => {
      expect(screen.getByText('open')).toBeInTheDocument();
    });
  });

  it('refreshTrigger_Change_ReloadsSessions', async () => {
    mockListSessions.mockResolvedValue([SESSION_A]);

    const { rerender } = renderSidebar({ refreshTrigger: 0 });

    await waitFor(() => screen.getByText('Hello from session A'));

    mockListSessions.mockResolvedValue([SESSION_A, SESSION_B]);

    rerender(
      <SessionSidebar
        currentSessionId={null}
        onSelect={jest.fn()}
        onNewSession={jest.fn()}
        refreshTrigger={1}
      />,
    );

    await waitFor(() => {
      expect(screen.getByText('Session B closed')).toBeInTheDocument();
    });
  });
});
