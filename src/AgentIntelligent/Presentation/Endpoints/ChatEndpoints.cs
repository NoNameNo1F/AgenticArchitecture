using System.Security.Claims;
using System.Text.Json;
using AgentIntelligent.Application.Chat;
using AgentIntelligent.Domain.Aggregates;
using AgentIntelligent.Domain.Repositories;

namespace AgentIntelligent.Presentation.Endpoints;

/// <summary>
/// Unified chat session endpoint group — /api/chat/sessions.
/// All endpoints require Bearer JWT auth. Ownership is enforced per-endpoint.
/// </summary>
public static class ChatEndpoints
{
    private static readonly JsonSerializerOptions SseJson = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented        = false
    };

    public static IEndpointRouteBuilder MapChatEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/chat/sessions")
                       .WithTags("Chat")
                       .RequireAuthorization();

        // ── POST /api/chat/sessions ───────────────────────────────────────────
        group.MapPost("/",
            async (CreateSessionRequest request, IChatSessionRepository repo, HttpContext ctx, CancellationToken ct) =>
            {
                var userId = GetSub(ctx);
                if (userId is null) return Results.Unauthorized();

                var session = ChatSession.Create(
                    userId,
                    enabledTools: request.EnabledTools,
                    providerId:   request.ProviderId,
                    modelName:    request.ModelName,
                    effort:       ParseEffort(request.Effort));

                await repo.SaveAsync(session, ct);

                return Results.Created($"/api/chat/sessions/{session.Id}", ToSessionResponse(session));
            })
            .WithName("CreateChatSession")
            .WithSummary("Create a new chat session")
            .Produces<SessionResponse>(StatusCodes.Status201Created)
            .Produces(StatusCodes.Status401Unauthorized);

        // ── GET /api/chat/sessions ────────────────────────────────────────────
        group.MapGet("/",
            async (IChatSessionRepository repo, HttpContext ctx, CancellationToken ct) =>
            {
                var userId = GetSub(ctx);
                if (userId is null) return Results.Unauthorized();

                var sessions = await repo.GetByUserIdAsync(userId, ct);
                return Results.Ok(new { items = sessions.Select(ToSessionResponse) });
            })
            .WithName("ListChatSessions")
            .WithSummary("List own chat sessions");

        // ── GET /api/chat/sessions/{id} ───────────────────────────────────────
        group.MapGet("/{id:guid}",
            async (Guid id, IChatSessionRepository repo, HttpContext ctx, CancellationToken ct) =>
            {
                var (session, error) = await GetOwnedSessionAsync(id, repo, ctx, ct);
                if (error is not null) return error;

                var turns  = await repo.GetTurnsBySessionAsync(id, ct);
                var events = await repo.GetActivityEventsAsync(id, ct);

                return Results.Ok(new
                {
                    session  = ToSessionResponse(session!),
                    turns    = turns.Select(ToTurnResponse),
                    activity = events.Select(ToActivityResponse)
                });
            })
            .WithName("GetChatSession")
            .WithSummary("Get full detail of a chat session");

        // ── DELETE /api/chat/sessions/{id} ────────────────────────────────────
        group.MapDelete("/{id:guid}",
            async (Guid id, IChatSessionRepository repo, IFileStorage fileStorage,
                   HttpContext ctx, CancellationToken ct) =>
            {
                var (_, error) = await GetOwnedSessionAsync(id, repo, ctx, ct);
                if (error is not null) return error;

                await repo.DeleteAsync(id, ct);
                await fileStorage.DeleteSessionDirectoryAsync(id, ct);

                return Results.NoContent();
            })
            .WithName("DeleteChatSession")
            .WithSummary("Delete a chat session and clean up files");

        // ── POST /api/chat/sessions/{id}/messages ─────────────────────────────
        group.MapPost("/{id:guid}/messages",
            async (Guid id, HttpContext ctx, IChatSessionRepository repo, ChatFacade facade, CancellationToken ct) =>
            {
                var (session, error) = await GetOwnedSessionAsync(id, repo, ctx, ct);
                if (error is not null) return error;
                _ = session;

                if (!ctx.Request.HasFormContentType)
                    return Results.BadRequest(ProblemDetail("InvalidRequest", "Request must be multipart/form-data", 400));

                var form = await ctx.Request.ReadFormAsync(ct);
                var text = form["text"].FirstOrDefault();
                if (string.IsNullOrWhiteSpace(text))
                    return Results.BadRequest(ProblemDetail("InvalidRequest", "Field 'text' is required", 400));

                var files = form.Files;

                // Validate file count
                var countError = FileValidator.ValidateCount(files.Count);
                if (countError is not null)
                    return Results.BadRequest(ProblemDetail("FileValidation", countError, 400));

                // Validate each file (allow-list + size + magic-byte sniffing)
                var uploadedFiles = new List<UploadedFile>();
                foreach (var file in files)
                {
                    var mimeType = file.ContentType;

                    var mimeError = FileValidator.ValidateMimeType(mimeType);
                    if (mimeError is not null)
                        return Results.BadRequest(ProblemDetail("FileValidation", mimeError, 400));

                    var sizeError = FileValidator.ValidateSize(file.Length);
                    if (sizeError is not null)
                        return Results.BadRequest(ProblemDetail("FileValidation", sizeError, 400));

                    // Content sniffing — must run before the stream is consumed by the facade.
                    using var sniffStream = file.OpenReadStream();
                    var sniffError = await FileValidator.SniffMimeAsync(sniffStream, mimeType, ct);
                    if (sniffError is not null)
                        return Results.BadRequest(ProblemDetail("FileValidation", sniffError, 400));

                    uploadedFiles.Add(new UploadedFile(file.FileName, mimeType, file.Length, file.OpenReadStream()));
                }

                var result = await facade.SendMessageAsync(id, text, uploadedFiles, ct);

                return Results.Ok(new
                {
                    turnId          = result.TurnId,
                    role            = result.Role,
                    content         = result.Content,
                    chosenPattern   = result.ChosenPattern,
                    attachmentCount = result.AttachmentCount
                });
            })
            .WithName("SendMessage")
            .WithSummary("Send a message in a chat session")
            .DisableAntiforgery();

        // ── GET /api/chat/sessions/{id}/stream (SSE) ──────────────────────────
        group.MapGet("/{id:guid}/stream",
            async (Guid id, HttpContext ctx, IChatSessionRepository repo,
                   IActivityEventBus eventBus, CancellationToken ct) =>
            {
                // ?token= query-param auth is handled by ApiKeyAuthenticationHandler.
                // GetSub reads the validated sub claim — never a raw query string.
                var userId = GetSub(ctx);
                if (userId is null) return Results.Unauthorized();

                var session = await repo.GetByIdAsync(id, ct);
                if (session is null) return Results.NotFound();

                if (!IsOwnerOrAdmin(session, ctx))
                    return Results.Forbid();

                ctx.Response.ContentType              = "text/event-stream";
                ctx.Response.Headers.CacheControl     = "no-cache";
                ctx.Response.Headers["X-Accel-Buffering"] = "no";

                var reader = eventBus.Subscribe(id);

                try
                {
                    await foreach (var evt in reader.ReadAllAsync(ct))
                    {
                        var json = JsonSerializer.Serialize(new
                        {
                            type      = evt.Type,
                            sessionId = evt.SessionId,
                            stepIndex = evt.StepIndex,
                            label     = evt.Label,
                            detail    = evt.Detail,
                            timestamp = evt.Timestamp
                        }, SseJson);

                        await ctx.Response.WriteAsync($"data: {json}\n\n", ct);
                        await ctx.Response.Body.FlushAsync(ct);
                    }
                }
                catch (OperationCanceledException) { /* client disconnected */ }

                return Results.Empty;
            })
            .WithName("StreamSession")
            .WithSummary("Subscribe to agent activity events via SSE");

        // ── PATCH /api/chat/sessions/{id}/config ──────────────────────────────
        group.MapPatch("/{id:guid}/config",
            async (Guid id, UpdateConfigRequest request, IChatSessionRepository repo,
                   ILlmProviderRepository providerRepo, HttpContext ctx, CancellationToken ct) =>
            {
                var (session, error) = await GetOwnedSessionAsync(id, repo, ctx, ct);
                if (error is not null) return error;

                Effort? parsedEffort = null;
                if (request.Effort is not null)
                {
                    if (!Enum.TryParse<Effort>(request.Effort, ignoreCase: true, out var e))
                        return Results.BadRequest(ProblemDetail("InvalidEffort", $"Unknown effort value '{request.Effort}'. Use Low, Balanced, or High.", 400));
                    parsedEffort = e;
                }

                Guid? providerId = request.ProviderId;
                string? warning  = null;

                // Validate provider if supplied
                if (request.ProviderId.HasValue)
                {
                    var provider = await providerRepo.GetByIdAsync(request.ProviderId.Value);
                    if (provider is null || !provider.IsActive)
                    {
                        providerId = null;
                        warning    = "Specified provider not found or inactive; falling back to platform default.";
                    }
                }

                session!.UpdateConfig(providerId, request.ModelName, parsedEffort);
                await repo.SaveAsync(session, ct);

                return Results.Ok(new
                {
                    providerId = session.ProviderId,
                    modelName  = session.ModelName,
                    effort     = session.Effort.ToString(),
                    warning
                });
            })
            .WithName("UpdateSessionConfig")
            .WithSummary("Update provider, model, or effort for a session");

        // ── PATCH /api/chat/sessions/{id}/tools ───────────────────────────────
        group.MapPatch("/{id:guid}/tools",
            async (Guid id, UpdateToolsRequest request, IChatSessionRepository repo, HttpContext ctx, CancellationToken ct) =>
            {
                var (session, error) = await GetOwnedSessionAsync(id, repo, ctx, ct);
                if (error is not null) return error;

                session!.SetEnabledTools(request.Enabled ?? []);
                await repo.SaveAsync(session, ct);

                return Results.Ok(new { enabled = session.EnabledTools });
            })
            .WithName("UpdateSessionTools")
            .WithSummary("Update the enabled tool list for a session");

        return app;
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static string? GetSub(HttpContext ctx) =>
        ctx.User.FindFirst(ClaimTypes.NameIdentifier)?.Value
        ?? ctx.User.FindFirst("sub")?.Value;

    private static bool IsAdmin(HttpContext ctx) =>
        ctx.User.IsInRole("admin") || ctx.User.HasClaim("role", "admin");

    private static bool IsOwnerOrAdmin(ChatSession session, HttpContext ctx)
    {
        if (IsAdmin(ctx)) return true;
        var sub = GetSub(ctx);
        return sub is not null && session.IsOwnedBy(sub);
    }

    private static async Task<(ChatSession? session, IResult? error)> GetOwnedSessionAsync(
        Guid id,
        IChatSessionRepository repo,
        HttpContext ctx,
        CancellationToken ct)
    {
        var session = await repo.GetByIdAsync(id, ct);
        if (session is null) return (null, Results.NotFound());
        if (!IsOwnerOrAdmin(session, ctx)) return (null, Results.Forbid());
        return (session, null);
    }

    private static Effort ParseEffort(string? raw) =>
        Enum.TryParse<Effort>(raw, ignoreCase: true, out var e) ? e : Effort.Balanced;

    private static SessionResponse ToSessionResponse(ChatSession s) => new(
        Id:           s.Id,
        UserId:       s.UserId,
        EnabledTools: s.EnabledTools,
        ProviderId:   s.ProviderId,
        ModelName:    s.ModelName,
        Effort:       s.Effort.ToString(),
        CreatedAt:    s.CreatedAt,
        ClosedAt:     s.ClosedAt);

    private static object ToTurnResponse(SessionTurn t) => new
    {
        id             = t.Id,
        sessionId      = t.SessionId,
        role           = t.Role,
        content        = t.Content,
        chosenPattern  = t.ChosenPattern,
        attachmentPaths = t.AttachmentPaths,
        createdAt      = t.CreatedAt
    };

    private static object ToActivityResponse(ActivityEventRecord r) => new
    {
        id         = r.Id,
        sessionId  = r.SessionId,
        turnId     = r.TurnId,
        eventType  = r.EventType,
        stepIndex  = r.StepIndex,
        label      = r.Label,
        detail     = r.Detail,
        occurredAt = r.OccurredAt
    };

    private static object ProblemDetail(string type, string detail, int status) => new
    {
        type,
        title  = type,
        status,
        detail
    };
}

// ── Request records ───────────────────────────────────────────────────────────

/// <summary>Request body for POST /api/chat/sessions.</summary>
public sealed record CreateSessionRequest(
    IEnumerable<string>? EnabledTools,
    Guid? ProviderId,
    string? ModelName,
    string? Effort);

/// <summary>Response model for a chat session.</summary>
public sealed record SessionResponse(
    Guid Id,
    string UserId,
    IReadOnlyList<string> EnabledTools,
    Guid? ProviderId,
    string? ModelName,
    string Effort,
    DateTime CreatedAt,
    DateTime? ClosedAt);

/// <summary>Request body for PATCH /api/chat/sessions/{id}/config.</summary>
public sealed record UpdateConfigRequest(
    Guid? ProviderId,
    string? ModelName,
    string? Effort);

/// <summary>Request body for PATCH /api/chat/sessions/{id}/tools.</summary>
public sealed record UpdateToolsRequest(
    IEnumerable<string>? Enabled);
