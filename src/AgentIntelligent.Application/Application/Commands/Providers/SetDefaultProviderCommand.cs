using AgentIntelligent.Application.Abstractions;
using AgentIntelligent.Domain.Exceptions;
using AgentIntelligent.Domain.Repositories;

namespace AgentIntelligent.Application.Commands.Providers;

public sealed record SetDefaultProviderCommand(Guid Id) : ICommand<ProviderResult>;

public sealed class SetDefaultProviderCommandHandler
    : ICommandHandler<SetDefaultProviderCommand, ProviderResult>
{
    private readonly ILlmProviderRepository _repository;

    public SetDefaultProviderCommandHandler(ILlmProviderRepository repository)
        => _repository = repository;

    public async Task<ProviderResult> HandleAsync(
        SetDefaultProviderCommand command, CancellationToken ct)
    {
        var provider = await _repository.GetByIdAsync(command.Id, ct)
            ?? throw new DomainException($"Provider '{command.Id}' not found.");

        if (!provider.IsActive)
            throw new DomainException("Cannot set an inactive provider as default. Activate it first.");

        await _repository.SetDefaultAsync(command.Id, ct);

        var updated = await _repository.GetByIdAsync(command.Id, ct);
        return ProviderResult.From(updated!);
    }
}
