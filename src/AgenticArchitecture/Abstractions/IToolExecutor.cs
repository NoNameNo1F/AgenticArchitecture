namespace AgenticArchitecture.Abstractions;

public interface IToolExecutor
{
    Task<string> ExecuteAsync(string toolName, Dictionary<string, object> arguments, CancellationToken ct = default);
    string GetToolDescriptions();
}