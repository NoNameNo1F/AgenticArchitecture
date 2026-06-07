using System.Text.Json;
using System.Threading.Channels;
using AgentIntelligent.Application.Commands.ContinueConversation;
using AgentIntelligent.Application.Commands.ProcessQuery;
using AgentIntelligent.Application.Dispatcher;
using AgentIntelligent.Application.Interfaces;
using AgentIntelligent.Application.Queries.GetPatterns;
using AgentIntelligent.Application.Queries.GetQueryHistory;
using AgentIntelligent.Application.Queries.GetSessionById;
using AgenticArchitecture;
using AgenticArchitecture.Models;

namespace AgentIntelligent.Presentation.Endpoints;

/// <summary>
/// Minimal-API endpoint group for the agent pipeline.
/// Each endpoint is a thin HTTP ↔ CQRS translation layer only.
/// Deprecated endpoints (query, sessions/{id}/continue, sessions/{id}/history)
/// now return 301 redirects to the unified /api/chat/* routes.
/// </summary>
public static class AgentEndpoints
{
    private static readonly JsonSerializerOptions _sseJson = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };

    public static IEndpointRouteBuilder MapAgentEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/agent").WithTags("Agent").RequireAuthorization();

        // ── POST /api/agent/query → 301 /api/chat/sessions ────────────────
        group.MapPost("/query", (HttpResponse response) =>
            {
                response.Headers.Location = "/api/chat/sessions";
                return Results.StatusCode(StatusCodes.Status301MovedPermanently);
            })
            .WithName("ProcessQuery")
            .WithSummary("[Deprecated] Redirects to POST /api/chat/sessions")
            .WithDescription("This endpoint is deprecated. Use POST /api/chat/sessions instead.");

        // ── GET /api/agent/sessions ────────────────────────────────────────
        group.MapGet("/sessions",
            async (IQueryDispatcher dispatcher, CancellationToken ct, int count = 10) =>
            {
                var result = await dispatcher
                    .DispatchAsync<GetQueryHistoryQuery, IReadOnlyList<QueryHistoryItem>>(
                        new GetQueryHistoryQuery(count), ct);
                return Results.Ok(result);
            })
            .WithName("GetQueryHistory")
            .WithSummary("Get recent query sessions")
            .WithDescription("Returns the most recent `count` sessions ordered by creation time descending. Backed by the in-memory DAL (`InMemoryQuerySessionRepository`).")
            .Produces<IReadOnlyList<QueryHistoryItem>>(StatusCodes.Status200OK);

        // ── GET /api/agent/sessions/{id} ───────────────────────────────────
        group.MapGet("/sessions/{id:guid}",
            async (Guid id, IQueryDispatcher dispatcher, CancellationToken ct) =>
            {
                var result = await dispatcher
                    .DispatchAsync<GetSessionByIdQuery, SessionDetailItem?>(
                        new GetSessionByIdQuery(id), ct);
                return result is null ? Results.NotFound() : Results.Ok(result);
            })
            .WithName("GetSessionById")
            .WithSummary("Get full detail of a specific query session")
            .WithDescription("Returns the complete `QuerySession` aggregate view including pattern selection, reasoning answer, and error (if failed).")
            .Produces<SessionDetailItem>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);

        // ── POST /api/agent/sessions/{id}/continue → 301 ─────────────────
        group.MapPost("/sessions/{id:guid}/continue", (Guid id, HttpResponse response) =>
            {
                response.Headers.Location = $"/api/chat/sessions/{id}/messages";
                return Results.StatusCode(StatusCodes.Status301MovedPermanently);
            })
            .WithName("ContinueConversation")
            .WithSummary("[Deprecated] Redirects to POST /api/chat/sessions/{id}/messages");

        // ── GET /api/agent/sessions/{id}/history → 301 ───────────────────
        group.MapGet("/sessions/{id:guid}/history", (Guid id, HttpResponse response) =>
            {
                response.Headers.Location = $"/api/chat/sessions/{id}";
                return Results.StatusCode(StatusCodes.Status301MovedPermanently);
            })
            .WithName("GetSessionHistory")
            .WithSummary("[Deprecated] Redirects to GET /api/chat/sessions/{id}");

        // ── POST /api/agent/query/stream (SSE) ────────────────────────────
        group.MapPost("/query/stream",
            async (ProcessQueryRequest body, IReasoningOrchestrator orchestrator,
                   HttpResponse response, CancellationToken ct) =>
            {
                response.ContentType = "text/event-stream";
                response.Headers.CacheControl = "no-cache";
                response.Headers["X-Accel-Buffering"] = "no";

                var channel = Channel.CreateBounded<ReasoningStep>(
                    new BoundedChannelOptions(200) { FullMode = BoundedChannelFullMode.DropOldest });

                // Run reasoning in a background task; channel is completed when done.
                var backgroundTask = Task.Run(async () =>
                {
                    using (ReasoningProgressContext.Use(channel.Writer))
                    {
                        try { await orchestrator.ProcessAsync(body.Query, ct); }
                        catch (OperationCanceledException) { /* client disconnected */ }
                        catch (Exception ex)
                        {
                            channel.Writer.TryWrite(new ReasoningStep("error", ex.Message));
                        }
                    }
                    channel.Writer.TryComplete();
                }, CancellationToken.None); // don't cancel the writer task on client disconnect

                // Forward events to the SSE stream until the channel is drained.
                try
                {
                    await foreach (var step in channel.Reader.ReadAllAsync(ct))
                    {
                        var json = JsonSerializer.Serialize(step, _sseJson);
                        await response.WriteAsync($"data: {json}\n\n", ct);
                        await response.Body.FlushAsync(ct);
                    }
                    await response.WriteAsync("data: {\"type\":\"done\",\"content\":\"\"}\n\n", ct);
                    await response.Body.FlushAsync(ct);
                }
                catch (OperationCanceledException) { /* client disconnected — ignore */ }

                await backgroundTask;
            })
            .WithName("StreamQuery")
            .WithSummary("Stream a query through the agent pipeline via Server-Sent Events")
            .WithDescription("""
                Returns a `text/event-stream` response. Each event is a JSON-encoded
                `ReasoningStep` object with a `type` field:
                  `pattern_selected` — which reasoning pattern was chosen and why
                  `thought`          — LLM reasoning text
                  `tool_call`        — structured tool invocation (name + args)
                  `observation`      — tool execution result
                  `phase`            — named phase boundary (PlanAndExecute / Reflection)
                  `final_answer`     — the completed answer
                  `error`            — pipeline error
                  `done`             — stream complete sentinel
                """);

        // ── GET /api/agent/patterns ────────────────────────────────────────
        group.MapGet("/patterns",
            async (IQueryDispatcher dispatcher, CancellationToken ct) =>
            {
                var result = await dispatcher
                    .DispatchAsync<GetPatternsQuery, IReadOnlyList<PatternInfo>>(
                        new GetPatternsQuery(), ct);
                return Results.Ok(result);
            })
            .WithName("GetPatterns")
            .WithSummary("List all reasoning patterns")
            .WithDescription("Returns static metadata for every supported reasoning pattern: description, phases, and the query keywords that trigger each one.")
            .Produces<IReadOnlyList<PatternInfo>>(StatusCodes.Status200OK);

        return app;
    }
}

/// <summary>Request body for <c>POST /api/agent/query</c>.</summary>
/// <param name="Query">The natural-language question or instruction to send to the agent.</param>
public sealed record ProcessQueryRequest(string Query);

/// <summary>Request body for <c>POST /api/agent/sessions/{id}/continue</c>.</summary>
/// <param name="Query">The next user message to append to the session.</param>
public sealed record ContinueConversationRequest(string Query);

/// <summary>Standard error response returned by <see cref="Middleware.ExceptionHandlingMiddleware"/>.</summary>
/// <param name="Type">Error category: <c>DomainError</c> or <c>InternalError</c>.</param>
/// <param name="Message">Human-readable error description.</param>
public sealed record ErrorResponse(string Type, string Message);
