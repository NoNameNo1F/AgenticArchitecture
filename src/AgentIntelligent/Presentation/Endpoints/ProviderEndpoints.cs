using AgentIntelligent.Application.Commands.Providers;
using AgentIntelligent.Application.Dispatcher;
using AgentIntelligent.Application.Models;
using AgentIntelligent.Application.Queries.GetModels;
using AgentIntelligent.Application.Queries.GetProviders;
using AgentIntelligent.Domain.Aggregates;

namespace AgentIntelligent.Presentation.Endpoints;

/// <summary>
/// Endpoints for managing LLM providers and browsing the model catalogue.
/// </summary>
public static class ProviderEndpoints
{
    public static IEndpointRouteBuilder MapProviderEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/providers").WithTags("LLM Providers").RequireAuthorization();

        // ── Model catalogue (static, no auth) ──────────────────────────────

        group.MapGet("/models",
            async (IQueryDispatcher dispatcher, CancellationToken ct) =>
            {
                var result = await dispatcher
                    .DispatchAsync<GetAllModelsQuery, IReadOnlyList<ProviderCatalog>>(
                        new GetAllModelsQuery(), ct);
                return Results.Ok(result);
            })
            .WithName("GetAllModelCatalogs")
            .WithSummary("Browse all provider model catalogues")
            .WithDescription("""
                Returns known models grouped by provider type with capabilities and notes.
                All providers also accept a **custom** model ID not listed here.
                Use the `id` field when creating or updating a provider.

                **Capability values:** `Text`, `TTS`, `Image`, `Video`, `Embedding`, `Code`
                """)
            .Produces<IReadOnlyList<ProviderCatalog>>(StatusCodes.Status200OK);

        group.MapGet("/models/{providerType}",
            async (string providerType, IQueryDispatcher dispatcher, CancellationToken ct) =>
            {
                var result = await dispatcher
                    .DispatchAsync<GetProviderCatalogQuery, ProviderCatalog?>(
                        new GetProviderCatalogQuery(providerType), ct);
                return result is null
                    ? Results.NotFound(new ErrorResponse("NotFound",
                        $"No catalogue found for provider type '{providerType}'. " +
                        "Valid types: Mock, Anthropic, OpenAI, Gemini, Zhipu, Ollama."))
                    : Results.Ok(result);
            })
            .WithName("GetProviderCatalog")
            .WithSummary("Browse models for a specific provider")
            .WithDescription("Returns the known model list, default base URL, and recommended model for the given provider type.")
            .Produces<ProviderCatalog>(StatusCodes.Status200OK)
            .Produces<ErrorResponse>(StatusCodes.Status404NotFound);

        // ── Provider CRUD ──────────────────────────────────────────────────

        group.MapGet("/",
            async (IQueryDispatcher dispatcher, CancellationToken ct) =>
            {
                var result = await dispatcher
                    .DispatchAsync<GetProvidersQuery, IReadOnlyList<ProviderResult>>(
                        new GetProvidersQuery(), ct);
                return Results.Ok(result);
            })
            .WithName("GetProviders")
            .WithSummary("List all configured LLM providers")
            .WithDescription("The provider with `isDefault: true` is used for all inference calls.")
            .Produces<IReadOnlyList<ProviderResult>>(StatusCodes.Status200OK);

        group.MapGet("/{id:guid}",
            async (Guid id, IQueryDispatcher dispatcher, CancellationToken ct) =>
            {
                var result = await dispatcher
                    .DispatchAsync<GetProviderByIdQuery, ProviderResult?>(
                        new GetProviderByIdQuery(id), ct);
                return result is null ? Results.NotFound() : Results.Ok(result);
            })
            .WithName("GetProviderById")
            .WithSummary("Get a specific LLM provider by ID")
            .Produces<ProviderResult>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);

        group.MapPost("/",
            async (AddProviderRequest req, ICommandDispatcher dispatcher, CancellationToken ct) =>
            {
                if (!Enum.TryParse<ProviderType>(req.ProviderType, ignoreCase: true, out var providerType))
                    return Results.BadRequest(new ErrorResponse("ValidationError",
                        $"Unknown provider type '{req.ProviderType}'. " +
                        "Valid values: Mock, Anthropic, OpenAI, Gemini, Zhipu, Ollama. " +
                        "Call GET /api/providers/models to see defaults."));

                // Use catalogue default model ID when caller omits the model
                var modelId = string.IsNullOrWhiteSpace(req.ModelId)
                    ? Domain.Aggregates.ProviderDefaults.GetDefaultModelId(providerType)
                    : req.ModelId;

                var result = await dispatcher
                    .DispatchAsync<AddProviderCommand, ProviderResult>(
                        new AddProviderCommand(
                            req.Name, providerType, modelId,
                            req.ApiKey, req.BaseUrl, req.IsDefault), ct);

                return Results.Created($"/api/providers/{result.Id}", result);
            })
            .WithName("AddProvider")
            .WithSummary("Register a new LLM provider")
            .WithDescription("""
                Adds a new LLM provider. `baseUrl` and `modelId` are optional — both are
                auto-filled from the catalogue defaults when omitted.

                Call `GET /api/providers/models` first to browse available models and default URLs.

                | Provider | API Key | Default base URL |
                |---|---|---|
                | `Mock` | — | — |
                | `Anthropic` | `sk-ant-...` | `https://api.anthropic.com` |
                | `OpenAI` | `sk-...` | `https://api.openai.com/v1` |
                | `Gemini` | Google AI key | `https://generativelanguage.googleapis.com` |
                | `Zhipu` | Zhipu key | `https://open.bigmodel.cn/api/paas/v4` |
                | `Ollama` | — | `http://localhost:11434` |
                """)
            .Produces<ProviderResult>(StatusCodes.Status201Created)
            .Produces<ErrorResponse>(StatusCodes.Status400BadRequest);

        group.MapPut("/{id:guid}",
            async (Guid id, UpdateProviderRequest req,
                   ICommandDispatcher dispatcher, CancellationToken ct) =>
            {
                var result = await dispatcher
                    .DispatchAsync<UpdateProviderCommand, ProviderResult>(
                        new UpdateProviderCommand(
                            id, req.Name, req.ModelId, req.ApiKey, req.BaseUrl), ct);
                return Results.Ok(result);
            })
            .WithName("UpdateProvider")
            .WithSummary("Update provider name, model, or API key")
            .WithDescription("Only non-null fields are applied. Send only what you want to change. Use `modelId: \"custom-model-id\"` to set a model not in the catalogue.")
            .Produces<ProviderResult>(StatusCodes.Status200OK)
            .Produces<ErrorResponse>(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status404NotFound);

        group.MapPost("/{id:guid}/set-default",
            async (Guid id, ICommandDispatcher dispatcher, CancellationToken ct) =>
            {
                var result = await dispatcher
                    .DispatchAsync<SetDefaultProviderCommand, ProviderResult>(
                        new SetDefaultProviderCommand(id), ct);
                return Results.Ok(result);
            })
            .WithName("SetDefaultProvider")
            .WithSummary("Switch the active default provider")
            .WithDescription("All inference calls will use this provider until another is set as default. Hot-swap — no restart required.")
            .Produces<ProviderResult>(StatusCodes.Status200OK)
            .Produces<ErrorResponse>(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status404NotFound);

        group.MapDelete("/{id:guid}",
            async (Guid id, ICommandDispatcher dispatcher, CancellationToken ct) =>
            {
                await dispatcher
                    .DispatchAsync<DeleteProviderCommand, bool>(
                        new DeleteProviderCommand(id), ct);
                return Results.NoContent();
            })
            .WithName("DeleteProvider")
            .WithSummary("Remove a provider configuration")
            .WithDescription("Cannot delete the current default provider — set another as default first.")
            .Produces(StatusCodes.Status204NoContent)
            .Produces<ErrorResponse>(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status404NotFound);

        return app;
    }
}

// ── Request bodies ─────────────────────────────────────────────────────────

/// <summary>
/// Request body for <c>POST /api/providers</c>.
/// <c>modelId</c> and <c>baseUrl</c> are optional — auto-filled from the catalogue when omitted.
/// </summary>
public sealed record AddProviderRequest(
    string Name,
    string ProviderType,
    string? ModelId  = null,
    string? ApiKey   = null,
    string? BaseUrl  = null,
    bool IsDefault   = false);

/// <summary>
/// Request body for <c>PUT /api/providers/{id}</c>.
/// All fields optional — only non-null values are applied.
/// Supply <c>modelId</c> to use a custom model not in the catalogue.
/// </summary>
public sealed record UpdateProviderRequest(
    string? Name    = null,
    string? ModelId = null,
    string? ApiKey  = null,
    string? BaseUrl = null);
