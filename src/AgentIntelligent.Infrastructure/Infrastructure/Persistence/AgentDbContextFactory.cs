using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace AgentIntelligent.Infrastructure.Persistence;

/// <summary>
/// Design-time factory used exclusively by EF Core CLI tools (migrations add, database update).
/// Not used at runtime — the real DbContext is registered via DependencyInjection.AddInfrastructure.
/// </summary>
public sealed class AgentDbContextFactory : IDesignTimeDbContextFactory<AgentDbContext>
{
    public AgentDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<AgentDbContext>();

        // Use a localhost connection string for design-time scaffolding.
        // The real connection string comes from environment/appsettings at runtime.
        var connectionString =
            Environment.GetEnvironmentVariable("AGENT_DB_CONNECTION")
            ?? "Host=localhost;Port=5432;Database=agentdb;Username=postgres;Password=postgres";

        optionsBuilder.UseNpgsql(connectionString,
            npgsql => npgsql.MigrationsAssembly(typeof(AgentDbContext).Assembly.FullName));

        return new AgentDbContext(optionsBuilder.Options);
    }
}
