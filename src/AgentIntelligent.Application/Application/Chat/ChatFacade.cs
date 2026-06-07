using AgentIntelligent.Application.Interfaces;
using AgentIntelligent.Domain.Aggregates;
using AgentIntelligent.Domain.Repositories;
using Microsoft.Extensions.Logging;

namespace AgentIntelligent.Application.Chat;

/// <summary>
/// Orchestrates a full chat turn:
/// 1. Saves the user turn to the DB
/// 2. Classifies the reasoning pattern
/// 3. Runs the agent orchestrator
/// 4. Saves the assistant turn to the DB
/// 5. Publishes activity.complete event
/// </summary>
public sealed class ChatFacade
{
    private readonly IChatSessionRepository _repository;
    private readonly IPatternClassifier     _classifier;
    private readonly IReasoningOrchestrator _orchestrator;
    private readonly IActivityEventBus      _eventBus;
    private readonly IFileStorage           _fileStorage;
    private readonly ILogger<ChatFacade>    _logger;

    public ChatFacade(
        IChatSessionRepository repository,
        IPatternClassifier classifier,
        IReasoningOrchestrator orchestrator,
        IActivityEventBus eventBus,
        IFileStorage fileStorage,
        ILogger<ChatFacade> logger)
    {
        _repository   = repository;
        _classifier   = classifier;
        _orchestrator = orchestrator;
        _eventBus     = eventBus;
        _fileStorage  = fileStorage;
        _logger       = logger;
    }

    public async Task<ChatTurnResult> SendMessageAsync(
        Guid sessionId,
        string text,
        IEnumerable<UploadedFile> files,
        CancellationToken ct = default)
    {
        var session = await _repository.GetByIdAsync(sessionId, ct)
            ?? throw new InvalidOperationException($"Session {sessionId} not found.");

        // ── Subscribe BEFORE any events are published so nothing is missed ────
        var eventReader = _eventBus.Subscribe(sessionId);

        // ── 1. Save files and build context ───────────────────────────────────
        var (attachmentPaths, fileContext) = await ProcessFilesAsync(sessionId, files, ct);

        // ── 2. Save user turn ─────────────────────────────────────────────────
        var userTurn = SessionTurn.Create(sessionId, "user", text, attachmentPaths: attachmentPaths);
        await _repository.SaveTurnAsync(userTurn, ct);

        // Publish activity.start
        PublishEvent(sessionId, "activity.start", 0, "Turn started", text);

        // ── 3. Classify pattern ───────────────────────────────────────────────
        var pattern = await _classifier.ClassifyPatternAsync(text, fileContext, session.Effort, ct);
        PublishEvent(sessionId, "activity.step", 1, "Pattern selected", pattern);

        // ── 4. Run orchestrator ───────────────────────────────────────────────
        var turns = await _repository.GetTurnsBySessionAsync(sessionId, ct);
        var history = turns
            .Select(t => new Domain.ValueObjects.ConversationTurn(t.Role, t.Content, t.CreatedAt))
            .ToList()
            .AsReadOnly();

        var agentQuery = BuildAgentQuery(text, fileContext);
        OrchestratorResponse response;
        try
        {
            response = await _orchestrator.ProcessAsync(agentQuery, history, ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Agent orchestrator failed for session {SessionId}", sessionId);
            PublishEvent(sessionId, "activity.error", 0, "Agent error", ex.Message);
            _eventBus.Complete(sessionId);
            throw;
        }

        // ── 5. Save assistant turn ────────────────────────────────────────────
        var assistantTurn = SessionTurn.Create(
            sessionId, "assistant", response.FinalAnswer,
            chosenPattern: pattern);
        await _repository.SaveTurnAsync(assistantTurn, ct);

        // ── 6. Publish complete and close channel ─────────────────────────────
        PublishEvent(sessionId, "activity.complete", 0, "Turn complete", response.FinalAnswer);
        _eventBus.Complete(sessionId);

        // ── 7. Drain channel and persist every event to DB ────────────────────
        await PersistActivityEventsAsync(eventReader, sessionId, assistantTurn.Id, ct);

        return new ChatTurnResult(
            TurnId:          assistantTurn.Id,
            Role:            "assistant",
            Content:         response.FinalAnswer,
            ChosenPattern:   pattern,
            AttachmentCount: attachmentPaths.Count);
    }

    // ── Private helpers ───────────────────────────────────────────────────────

    private async Task<(List<string> paths, string context)> ProcessFilesAsync(
        Guid sessionId,
        IEnumerable<UploadedFile> files,
        CancellationToken ct)
    {
        var paths        = new List<string>();
        var contextParts = new List<string>();

        foreach (var file in files)
        {
            var (path, textContent) = await _fileStorage.SaveFileAsync(
                sessionId, file.FileName, file.MimeType, file.Stream, ct);

            paths.Add(path);

            if (textContent is not null)
            {
                var safeName = System.IO.Path.GetFileName(file.FileName);
                contextParts.Add($"[File: {safeName}]\n{textContent}");
            }
        }

        return (paths, string.Join("\n\n", contextParts));
    }

    private static string BuildAgentQuery(string text, string fileContext) =>
        string.IsNullOrWhiteSpace(fileContext)
            ? text
            : $"{text}\n\n--- Attached file context ---\n{fileContext}";

    private void PublishEvent(Guid sessionId, string type, int step, string label, string? detail)
    {
        _eventBus.Publish(sessionId, new AgentActivityEvent(
            Type:      type,
            SessionId: sessionId,
            StepIndex: step,
            Label:     label,
            Detail:    detail,
            Timestamp: DateTime.UtcNow));
    }

    private async Task PersistActivityEventsAsync(
        System.Threading.Channels.ChannelReader<IAgentActivityEvent> reader,
        Guid sessionId,
        Guid turnId,
        CancellationToken ct)
    {
        // The channel is already Complete() at this point — ReadAllAsync will
        // drain all buffered events and return when the channel is empty.
        await foreach (var evt in reader.ReadAllAsync(ct))
        {
            var record = ActivityEventRecord.Create(
                sessionId, turnId, evt.Type, evt.StepIndex, evt.Label, evt.Detail);
            await _repository.SaveActivityEventAsync(record, ct);
        }
    }
}

/// <summary>Result returned by <see cref="ChatFacade.SendMessageAsync"/>.</summary>
public sealed record ChatTurnResult(
    Guid TurnId,
    string Role,
    string Content,
    string ChosenPattern,
    int AttachmentCount);

/// <summary>Represents a validated uploaded file ready for processing.</summary>
public sealed record UploadedFile(
    string FileName,
    string MimeType,
    long SizeBytes,
    Stream Stream);
