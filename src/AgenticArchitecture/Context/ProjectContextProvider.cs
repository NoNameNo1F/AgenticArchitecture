using System.Text;
using AgenticArchitecture.Abstractions;
using AgenticArchitecture.Models;

namespace AgenticArchitecture.Context;

public class ProjectContextProvider : IContextProvider
{
    private readonly string _rootPath;
    private static readonly HashSet<string> SkipDirs = ["bin", "obj", ".git", ".vs", "node_modules"];

    public int Priority => 80;
    public ContextSectionType Type => ContextSectionType.ProjectStructure;

    public ProjectContextProvider(string rootPath)
    {
        _rootPath = rootPath;
    }

    public Task<ContextSection> GatherAsync(CancellationToken ct = default)
    {
        var sb = new StringBuilder();
        BuildTree(_rootPath, sb, depth: 0, maxDepth: 3);

        return Task.FromResult(new ContextSection
        {
            Label = "Project Structure",
            Content = sb.ToString(),
            Priority = Priority,
            Type = Type
        });
    }

    private static void BuildTree(string path, StringBuilder sb, int depth, int maxDepth)
    {
        if (depth > maxDepth || !Directory.Exists(path))
            return;

        var indent = new string(' ', depth * 2);
        var dirName = depth == 0 ? path : Path.GetFileName(path);
        sb.AppendLine($"{indent}{dirName}/");

        try
        {
            foreach (var file in Directory.GetFiles(path).OrderBy(f => f))
            {
                var ext = Path.GetExtension(file);
                if (ext is ".cs" or ".json" or ".csproj" or ".sln" or ".http" or ".txt")
                    sb.AppendLine($"{indent}  {Path.GetFileName(file)}");
            }

            foreach (var dir in Directory.GetDirectories(path).OrderBy(d => d))
            {
                var name = Path.GetFileName(dir);
                if (!SkipDirs.Contains(name))
                    BuildTree(dir, sb, depth + 1, maxDepth);
            }
        }
        catch (UnauthorizedAccessException) { /* skip protected dirs */ }
    }
}
