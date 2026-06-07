using System.ComponentModel;
using System.Text.Json;
using AgentIntelligent.Application.Commands.ContinueConversation;
using AgentIntelligent.Application.Commands.ProcessQuery;
using AgentIntelligent.Application.Dispatcher;
using AgentIntelligent.Application.Queries.GetQueryHistory;
using AgentIntelligent.Application.Queries.GetSessionById;
using ModelContextProtocol.Server;

namespace AgentIntelligent.McpServer.Tools;

/// <summary>
/// MCP tools that expose the agent query pipeline to external AI models (e.g., Claude.ai).
/// Each method maps 1-to-1 to an existing Application Layer command or query.
/// DI services are injected per-call via method parameters — no constructor needed.
/// </summary>
[McpServerToolType]
public sealed class AgentQueryTools
{
    private static readonly JsonSerializerOptions _json = new()
    {
        WriteIndented = false,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    // ── process_query ──────────────────────────────────────────────────────

    [McpServerTool(Name = "process_query")]
    [Description(
        "Submit a natural-language question or task to the AI agent pipeline. " +
        "The agent autonomously selects a reasoning pattern (ChainOfThought, ReAct, " +
        "PlanAndExecute, or Reflection), executes it, and returns the final answer. " +
        "Returns a session ID that can be used with continue_conversation for follow-up turns.")]
    public async Task<string> ProcessQuery(
        ICommandDispatcher dispatcher,
        [Description("The natural-language query or task for the agent to process.")]
        string query,
        CancellationToken ct = default)
    {
        var result = await dispatcher.DispatchAsync<ProcessQueryCommand, ProcessQueryResult>(
            new ProcessQueryCommand(query), ct);

        return JsonSerializer.Serialize(new
        {
            sessionId        = result.SessionId,
            status           = result.Status,
            pattern          = result.Orchestration.SelectedPattern,
            patternReason    = result.Orchestration.SelectionReason,
            answer           = result.Reasoning.Answer,
            success          = result.Reasoning.Success,
            completedAt      = result.CompletedAt
        }, _json);
    }

    // ── continue_conversation ──────────────────────────────────────────────

    [McpServerTool(Name = "continue_conversation")]
    [Description(
        "Continue a multi-turn conversation in an existing session. " +
        "Appends the new user message to the session history and runs another reasoning pass. " +
        "Use the session_id returned by process_query or a previous continue_conversation call.")]
    public async Task<string> ContinueConversation(
        ICommandDispatcher dispatcher,
        [Description("The session ID returned by a previous process_query or continue_conversation call.")]
        string sessionId,
        [Description("The follow-up message or question from the user.")]
        string message,
        CancellationToken ct = default)
    {
        if (!Guid.TryParse(sessionId, out var id))
            return JsonSerializer.Serialize(new { error = $"Invalid session_id: '{sessionId}'" }, _json);

        var result = await dispatcher.DispatchAsync<ContinueConversationCommand, ProcessQueryResult>(
            new ContinueConversationCommand(id, message), ct);

        return JsonSerializer.Serialize(new
        {
            sessionId     = result.SessionId,
            status        = result.Status,
            answer        = result.Reasoning.Answer,
            success       = result.Reasoning.Success,
            completedAt   = result.CompletedAt
        }, _json);
    }

    // ── get_session ────────────────────────────────────────────────────────

    [McpServerTool(Name = "get_session")]
    [Description(
        "Retrieve the full details of a session, including the complete conversation history " +
        "(all user and assistant turns), the selected reasoning pattern, and the final answer.")]
    public async Task<string> GetSession(
        IQueryDispatcher dispatcher,
        [Description("The session ID to retrieve.")]
        string sessionId,
        CancellationToken ct = default)
    {
        if (!Guid.TryParse(sessionId, out var id))
            return JsonSerializer.Serialize(new { error = $"Invalid session_id: '{sessionId}'" }, _json);

        var session = await dispatcher.DispatchAsync<GetSessionByIdQuery, SessionDetailItem?>(
            new GetSessionByIdQuery(id), ct);

        if (session is null)
            return JsonSerializer.Serialize(new { error = $"Session '{sessionId}' not found." }, _json);

        return JsonSerializer.Serialize(session, _json);
    }

    // ── list_recent_sessions ───────────────────────────────────────────────

    [McpServerTool(Name = "list_recent_sessions")]
    [Description(
        "List the most recent agent sessions. Returns session summaries including " +
        "the original query, status, selected reasoning pattern, and timestamps.")]
    public async Task<string> ListRecentSessions(
        IQueryDispatcher dispatcher,
        [Description("Maximum number of sessions to return (1–50, default 10).")]
        int count = 10,
        CancellationToken ct = default)
    {
        count = Math.Clamp(count, 1, 50);
        var sessions = await dispatcher.DispatchAsync<GetQueryHistoryQuery, IReadOnlyList<QueryHistoryItem>>(
            new GetQueryHistoryQuery(count), ct);

        return JsonSerializer.Serialize(sessions, _json);
    }
}
