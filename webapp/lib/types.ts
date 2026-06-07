// ── Chat Session DTOs ────────────────────────────────────────────────────────

export type EffortTier = 'Low' | 'Balanced' | 'High';

export interface CreateSessionRequest {
  enabledTools?: string[];
  providerId?: string;
  modelName?: string;
  effort?: EffortTier;
}

export interface ChatSessionSummary {
  id: string;
  createdAt: string;
  closedAt: string | null;
  turnCount: number;
  lastMessage: string | null;
  effort: EffortTier;
  modelName: string | null;
}

export interface SessionTurn {
  id: string;
  role: 'user' | 'assistant';
  content: string;
  chosenPattern: string | null;
  attachmentCount: number;
  createdAt: string;
}

export interface ChatSessionDetail {
  id: string;
  enabledTools: string[];
  providerId: string | null;
  modelName: string | null;
  effort: EffortTier;
  createdAt: string;
  closedAt: string | null;
  turns: SessionTurn[];
}

export interface SendMessageResponse {
  turnId: string;
  role: 'assistant';
  content: string;
  chosenPattern: string | null;
  attachmentCount: number;
}

export interface SessionConfig {
  providerId?: string;
  modelName?: string;
  effort?: EffortTier;
}

export interface SessionConfigResponse {
  providerId: string | null;
  modelName: string | null;
  effort: EffortTier;
}

export interface ToolsUpdateRequest {
  enabled: string[];
}

export interface ToolsUpdateResponse {
  enabled: string[];
}

// ── Activity Events (SSE) ────────────────────────────────────────────────────

export type ActivityEventType =
  | 'activity.start'
  | 'activity.step'
  | 'activity.tool_call'
  | 'activity.tool_result'
  | 'activity.complete'
  | 'activity.error';

export interface ActivityEvent {
  type: ActivityEventType;
  sessionId: string;
  stepIndex: number;
  label: string;
  detail: string | null;
  timestamp: string;
}

// ── Client-side conversation state ──────────────────────────────────────────

export interface AttachmentMeta {
  name: string;
  size: number;
  type: string;
}

export interface ConversationMessage {
  role: 'user' | 'assistant';
  content: string;
  chosenPattern?: string;
  attachments?: AttachmentMeta[];
  isStreaming?: boolean;
  activityEvents?: ActivityEvent[];
}

// ── Provider DTOs (unchanged) ────────────────────────────────────────────────

export interface ProviderResult {
  id: string;
  name: string;
  providerType: string;
  modelId: string;
  apiKeyMasked: string | null;
  baseUrl: string | null;
  isActive: boolean;
  isDefault: boolean;
  createdAt: string;
  updatedAt: string;
}

// ── MCP server DTOs (unchanged) ─────────────────────────────────────────────

export interface McpServerInfo {
  name: string;
  toolCount: number;
  tools: string[];
}

// ── Mutation request types ────────────────────────────────────────────────────

export interface AddProviderRequest {
  name: string;
  providerType: string;
  apiKey?: string;
  modelId?: string;
  baseUrl?: string;
  isDefault?: boolean;
}

export interface AddMcpServerRequest {
  name: string;
  command: string;
  args: string[];
}
