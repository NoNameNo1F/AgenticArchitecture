using AgentIntelligent.Application.Abstractions;
using AgentIntelligent.Domain.Exceptions;
using AgentIntelligent.Domain.Repositories;

namespace AgentIntelligent.Application.Commands.Providers;

public sealed record UpdateProviderCommand(
    Guid Id,
    string? Name    = null,
    string? ModelId = null,
    string? ApiKey  = null,
    string? BaseUrl = null)
    : ICommand<ProviderResult>;

public sealed class UpdateProviderCommandHandler
    : ICommandHandler<UpdateProviderCommand, ProviderResult>
{
    private readonly ILlmProviderRepository _repository;

    public UpdateProviderCommandHandler(ILlmProviderRepository repository)
        => _repository = repository;

    public async Task<ProviderResult> HandleAsync(
        UpdateProviderCommand command, CancellationToken ct)
    {
        var provider = await _repository.GetByIdAsync(command.Id, ct)
            ?? throw new DomainException($"Provider '{command.Id}' not found.");

        if (!string.IsNullOrWhiteSpace(command.Name))    provider.Rename(command.Name);
        if (!string.IsNullOrWhiteSpace(command.ModelId)) provider.UpdateModel(command.ModelId);
        if (!string.IsNullOrWhiteSpace(command.ApiKey))  provider.UpdateApiKey(command.ApiKey);
        if (command.BaseUrl is not null)                  provider.UpdateBaseUrl(command.BaseUrl);

        await _repository.UpdateAsync(provider, ct);
        return ProviderResult.From(provider);
    }
}
