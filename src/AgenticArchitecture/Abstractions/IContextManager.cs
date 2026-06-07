using AgenticArchitecture.Models;

namespace AgenticArchitecture.Abstractions;

public interface IContextManager
{
    void AddSection(ContextSection section);
    ConversationPayload BuildPayload(IEnumerable<ContextMessage> history);
}