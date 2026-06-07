using System.ComponentModel;
using System.Text.Json;
using AgentIntelligent.Application.Commands.Providers;
using AgentIntelligent.Application.Dispatcher;
using AgentIntelligent.Application.Queries.GetProviders;
using AgentIntelligent.Domain.Aggregates;
using ModelContextProtocol.Server;

namespace AgentIntelligent.McpServer.Tools;

/// <summary>
/// MCP tools for managing LLM provider configuration.
/// Exposes CRUD operations on providers so external AI agents can
/// reconfigure which LLM backend the reasoning pipeline uses.
/// </summary>
[McpServerToolType]
public sealed class ProviderManagementTools
{
    private static readonly JsonSerializerOptions _json = new()
    {
        WriteIndented = false,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    // ── list_providers ─────────────────────────────────────────────────────

    [McpServerTool(Name = "list_providers")]
    [Description(
        "List all configured LLM providers. " +
        "Returns provider details including type, model ID, active/default status, and masked API key.")]
    public async Task<string> ListProviders(
        IQueryDispatcher dispatcher,
        CancellationToken ct = default)
    {
        var providers = await dispatcher.DispatchAsync<GetProvidersQuery, IReadOnlyList<ProviderResult>>(
            new GetProvidersQuery(), ct);
        return JsonSerializer.Serialize(providers, _json);
    }

    // ── add_provider ───────────────────────────────────────────────────────

    [McpServerTool(Name = "add_provider")]
    [Description(
        "Add a new LLM provider. " +
        "Supported provider_type values: Mock, Anthropic, OpenAI, Ollama, Zhipu, Gemini. " +
        "api_key is required for all types except Mock. " +
        "base_url is optional; defaults are used for known providers. " +
        "Set is_default=true to make this provider the active default.")]
    public async Task<string> AddProvider(
        ICommandDispatcher dispatcher,
        [Description("Display name for this provider (e.g. 'Claude Sonnet 4.5').")]
        string name,
        [Description("Provider type: Mock | Anthropic | OpenAI | Ollama | Zhipu | Gemini")]
        string providerType,
        [Description("Model identifier (e.g. 'claude-sonnet-4-5-20251001', 'gpt-4o', 'llama3').")]
        string modelId,
        [Description("API key — required for all providers except Mock.")]
        string? apiKey = null,
        [Description("Override the provider's base URL (optional; useful for self-hosted Ollama).")]
        string? baseUrl = null,
        [Description("Set this provider as the default for new queries.")]
        bool isDefault = false,
        CancellationToken ct = default)
    {
        if (!Enum.TryParse<ProviderType>(providerType, ignoreCase: true, out var type))
            return JsonSerializer.Serialize(
                new { error = $"Unknown provider_type '{providerType}'. Valid values: {string.Join(", ", Enum.GetNames<ProviderType>())}" },
                _json);

        var result = await dispatcher.DispatchAsync<AddProviderCommand, ProviderResult>(
            new AddProviderCommand(name, type, modelId, apiKey, baseUrl, isDefault), ct);

        return JsonSerializer.Serialize(result, _json);
    }

    // ── set_default_provider ───────────────────────────────────────────────

    [McpServerTool(Name = "set_default_provider")]
    [Description(
        "Set an existing provider as the default. " +
        "The default provider is used for all new reasoning requests. " +
        "Use list_providers to get the provider ID.")]
    public async Task<string> SetDefaultProvider(
        ICommandDispatcher dispatcher,
        [Description("The provider ID (UUID) to make the default.")]
        string providerId,
        CancellationToken ct = default)
    {
        if (!Guid.TryParse(providerId, out var id))
            return JsonSerializer.Serialize(new { error = $"Invalid provider_id: '{providerId}'" }, _json);

        var result = await dispatcher.DispatchAsync<SetDefaultProviderCommand, ProviderResult>(
            new SetDefaultProviderCommand(id), ct);

        return JsonSerializer.Serialize(result, _json);
    }

    // ── delete_provider ────────────────────────────────────────────────────

    [McpServerTool(Name = "delete_provider")]
    [Description(
        "Delete a provider by ID. " +
        "Use list_providers to get the provider ID. " +
        "Cannot delete the provider currently set as default — change the default first.")]
    public async Task<string> DeleteProvider(
        ICommandDispatcher dispatcher,
        [Description("The provider ID (UUID) to delete.")]
        string providerId,
        CancellationToken ct = default)
    {
        if (!Guid.TryParse(providerId, out var id))
            return JsonSerializer.Serialize(new { error = $"Invalid provider_id: '{providerId}'" }, _json);

        var deleted = await dispatcher.DispatchAsync<DeleteProviderCommand, bool>(
            new DeleteProviderCommand(id), ct);

        return JsonSerializer.Serialize(new { deleted, providerId }, _json);
    }
}
