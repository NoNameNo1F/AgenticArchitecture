using AgentIntelligent.Application.Abstractions;
using AgentIntelligent.Application.Chat;
using AgentIntelligent.Infrastructure.Chat;
using AgentIntelligent.Application.Commands.ContinueConversation;
using AgentIntelligent.Application.Commands.ProcessQuery;
using AgentIntelligent.Application.Commands.Providers;
using AgentIntelligent.Application.Dispatcher;
using AgentIntelligent.Application.Interfaces;
using AgentIntelligent.Application.Queries.GetPatterns;
using AgentIntelligent.Application.Models;
using AgentIntelligent.Application.Queries.GetModels;
using AgentIntelligent.Application.Queries.GetProviders;
using AgentIntelligent.Application.Queries.GetQueryHistory;
using AgentIntelligent.Application.Queries.GetSessionById;
using AgentIntelligent.Domain.Aggregates;
using AgentIntelligent.Domain.Repositories;
using AgentIntelligent.Infrastructure.Llm;
using AgentIntelligent.Infrastructure.Persistence;
using AgentIntelligent.Infrastructure.Reasoning;
using AgenticArchitecture.Abstractions;
using AgenticArchitecture.Context;
using AgenticArchitecture.Infrastructure;
using AgenticArchitecture.Reasoning;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace AgentIntelligent.Infrastructure;

public static class DependencyInjection
{
    // ── Application layer ──────────────────────────────────────────────────

    /// <summary>Registers CQRS handlers and the in-process dispatcher.</summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // ── Command handlers ───────────────────────────────────────────────
        services.AddScoped<
            ICommandHandler<ProcessQueryCommand, ProcessQueryResult>,
            ProcessQueryCommandHandler>();

        services.AddScoped<
            ICommandHandler<ContinueConversationCommand, ProcessQueryResult>,
            ContinueConversationCommandHandler>();

        services.AddScoped<
            ICommandHandler<AddProviderCommand, ProviderResult>,
            AddProviderCommandHandler>();

        services.AddScoped<
            ICommandHandler<UpdateProviderCommand, ProviderResult>,
            UpdateProviderCommandHandler>();

        services.AddScoped<
            ICommandHandler<DeleteProviderCommand, bool>,
            DeleteProviderCommandHandler>();

        services.AddScoped<
            ICommandHandler<SetDefaultProviderCommand, ProviderResult>,
            SetDefaultProviderCommandHandler>();

        // ── Query handlers ─────────────────────────────────────────────────
        services.AddScoped<
            IQueryHandler<GetQueryHistoryQuery, IReadOnlyList<QueryHistoryItem>>,
            GetQueryHistoryHandler>();

        services.AddScoped<
            IQueryHandler<GetPatternsQuery, IReadOnlyList<PatternInfo>>,
            GetPatternsHandler>();

        services.AddScoped<
            IQueryHandler<GetSessionByIdQuery, SessionDetailItem?>,
            GetSessionByIdHandler>();

        services.AddScoped<
            IQueryHandler<GetProvidersQuery, IReadOnlyList<ProviderResult>>,
            GetProvidersHandler>();

        services.AddScoped<
            IQueryHandler<GetProviderByIdQuery, ProviderResult?>,
            GetProviderByIdHandler>();

        services.AddScoped<
            IQueryHandler<GetAllModelsQuery, IReadOnlyList<ProviderCatalog>>,
            GetAllModelsHandler>();

        services.AddScoped<
            IQueryHandler<GetProviderCatalogQuery, ProviderCatalog?>,
            GetProviderCatalogHandler>();

        // ── In-process dispatcher ──────────────────────────────────────────
        services.AddScoped<InProcessDispatcher>();
        services.AddScoped<ICommandDispatcher>(sp =>
            sp.GetRequiredService<InProcessDispatcher>());
        services.AddScoped<IQueryDispatcher>(sp =>
            sp.GetRequiredService<InProcessDispatcher>());

        // ── Chat application services ──────────────────────────────────────
        services.AddSingleton<IActivityEventBus, ActivityEventBus>();
        services.AddScoped<IPatternClassifier, PatternClassifier>();
        services.AddScoped<IFileStorage, FileStorage>();
        services.AddScoped<ChatFacade>();

        return services;
    }

    // ── Infrastructure layer ───────────────────────────────────────────────

    /// <summary>
    /// Registers DAL, LLM provider repository, dynamic LLM client,
    /// context providers, reasoners, and the reasoning orchestrator adapter.
    /// Automatically seeds a Mock provider (and Anthropic if env key is set).
    /// </summary>
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // ── DAL — swap to EF Core when a connection string is configured ──
        var connectionString = configuration.GetConnectionString("Default");
        if (!string.IsNullOrWhiteSpace(connectionString))
        {
            services.AddDbContext<AgentDbContext>(opts =>
                opts
                    .UseNpgsql(connectionString,
                        npgsql => npgsql.MigrationsAssembly(
                            typeof(AgentDbContext).Assembly.FullName))
                    // Suppress EF9 snapshot-mismatch warning: the migration schema is correct;
                    // re-scaffolding is blocked by a Npgsql text[] serialization bug (NullabilityInfoContext).
                    .ConfigureWarnings(w => w.Ignore(
                        Microsoft.EntityFrameworkCore.Diagnostics.RelationalEventId.PendingModelChangesWarning)));

            services.AddScoped<IQuerySessionRepository, EfQuerySessionRepository>();
            services.AddScoped<ILlmProviderRepository, EfLlmProviderRepository>();
            services.AddScoped<IChatSessionRepository, EfChatSessionRepository>();

            services.AddHealthChecks()
                    .AddDbContextCheck<AgentDbContext>("database");
        }
        else
        {
            services.AddSingleton<IQuerySessionRepository, InMemoryQuerySessionRepository>();
            services.AddSingleton<ILlmProviderRepository, InMemoryLlmProviderRepository>();
            services.AddSingleton<IChatSessionRepository, InMemoryChatSessionRepository>();

            services.AddHealthChecks();
        }

        // ── Dynamic LLM client (reads active provider at call time) ────────
        services.AddScoped<ILlmClient, DynamicLlmClient>();

        // ── MCP client manager (singleton — holds live server connections) ─
        services.AddSingleton<McpClientManager>(sp =>
            new McpClientManager(sp.GetRequiredService<ILoggerFactory>()));

        // ── Tool executor ──────────────────────────────────────────────────
        // Use real MCP executor when Agent:UseMockTools is false (default: false = real)
        var useMockTools = bool.TryParse(configuration["Agent:UseMockTools"], out var b) && b;
        if (useMockTools)
            services.AddSingleton<IToolExecutor, MockToolExecutor>();
        else
            services.AddSingleton<IToolExecutor>(sp =>
                new RealMcpToolExecutor(sp.GetRequiredService<McpClientManager>()));

        // ── Context providers ──────────────────────────────────────────────
        services.AddSingleton<IContextProvider, RulesContextProvider>();
        services.AddSingleton<IContextProvider>(_ =>
            new ProjectContextProvider(
                Path.GetFullPath(
                    Path.Combine(AppContext.BaseDirectory, @"..\..\..\..\..\"))));

        // ── Context manager ────────────────────────────────────────────────
        services.AddScoped<IContextManager, ContextWindowManager>();

        // ── Reasoners ──────────────────────────────────────────────────────
        services.AddScoped<IReasoner, ChainOfThoughtReasoner>();
        services.AddScoped<IReasoner, ReActReasoner>();
        services.AddScoped<IReasoner, PlanAndExecuteReasoner>();
        services.AddScoped<IReasoner, ReflectionReasoner>();

        // ── Core orchestrator from AgenticArchitecture ─────────────────────
        services.AddScoped<ReasoningOrchestrator>();

        // ── Adapter: Application port → Infrastructure impl ────────────────
        services.AddScoped<IReasoningOrchestrator, ReasoningOrchestratorAdapter>();

        return services;
    }

    // ── Startup seeding ────────────────────────────────────────────────────

    /// <summary>
    /// Seeds the provider store on startup.
    /// Always adds a Mock provider. If ANTHROPIC_API_KEY is set, also seeds
    /// an Anthropic provider and makes it the default.
    /// </summary>
    /// <summary>
    /// When EF Core is active, applies any pending migrations automatically.
    /// </summary>
    public static async Task MigrateAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetService<AgentDbContext>();
        if (db is not null)
            await db.Database.MigrateAsync();
    }

    public static async Task SeedProvidersAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var repo   = scope.ServiceProvider.GetRequiredService<ILlmProviderRepository>();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<InMemoryLlmProviderRepository>>();

        // Skip seeding if the store already has providers (EF persistence across restarts)
        var existing = await repo.GetAllAsync();
        if (existing.Count > 0) return;

        // Seed Mock (always available, never the default — requires explicit selection)
        var apiKey = Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY");

        var mock = LlmProvider.Create(
            name:         "Mock (built-in)",
            providerType: ProviderType.Mock,
            modelId:      "mock-v1",
            isDefault:    false);

        await repo.SaveAsync(mock);

        logger.LogInformation("Seeded provider: {Name} (default=false)", mock.Name);

        // Seed Anthropic if env key available
        if (!string.IsNullOrEmpty(apiKey))
        {
            var anthropic = LlmProvider.Create(
                name:         "Anthropic Claude",
                providerType: ProviderType.Anthropic,
                modelId:      "claude-sonnet-4-20250514",
                apiKey:       apiKey,
                isDefault:    true);

            await repo.SaveAsync(anthropic);
            await repo.SetDefaultAsync(anthropic.Id);

            logger.LogInformation("Seeded provider: {Name} (default=true)", anthropic.Name);
        }
    }
}
