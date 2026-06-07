using AgentIntelligent.Application.Abstractions;
using AgentIntelligent.Domain.Exceptions;
using AgentIntelligent.Domain.Repositories;

namespace AgentIntelligent.Application.Commands.Providers;

public sealed record DeleteProviderCommand(Guid Id) : ICommand<bool>;

public sealed class DeleteProviderCommandHandler
    : ICommandHandler<DeleteProviderCommand, bool>
{
    private readonly ILlmProviderRepository _repository;

    public DeleteProviderCommandHandler(ILlmProviderRepository repository)
        => _repository = repository;

    public async Task<bool> HandleAsync(DeleteProviderCommand command, CancellationToken ct)
    {
        var provider = await _repository.GetByIdAsync(command.Id, ct)
            ?? throw new DomainException($"Provider '{command.Id}' not found.");

        if (provider.IsDefault)
            throw new DomainException("Cannot delete the default provider. Set another provider as default first.");

        await _repository.DeleteAsync(command.Id, ct);
        return true;
    }
}
