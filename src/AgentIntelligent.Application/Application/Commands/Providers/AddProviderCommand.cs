using AgentIntelligent.Application.Abstractions;
using AgentIntelligent.Domain.Aggregates;
using AgentIntelligent.Domain.Repositories;

namespace AgentIntelligent.Application.Commands.Providers;

public sealed record AddProviderCommand(
    string Name,
    ProviderType ProviderType,
    string ModelId,
    string? ApiKey  = null,
    string? BaseUrl = null,
    bool IsDefault  = false)
    : ICommand<ProviderResult>;

public sealed class AddProviderCommandHandler
    : ICommandHandler<AddProviderCommand, ProviderResult>
{
    private readonly ILlmProviderRepository _repository;

    public AddProviderCommandHandler(ILlmProviderRepository repository)
        => _repository = repository;

    public async Task<ProviderResult> HandleAsync(
        AddProviderCommand command, CancellationToken ct)
    {
        var provider = LlmProvider.Create(
            command.Name,
            command.ProviderType,
            command.ModelId,
            command.ApiKey,
            command.BaseUrl,
            command.IsDefault);

        await _repository.SaveAsync(provider, ct);

        if (command.IsDefault)
            await _repository.SetDefaultAsync(provider.Id, ct);

        return ProviderResult.From(provider);
    }
}
