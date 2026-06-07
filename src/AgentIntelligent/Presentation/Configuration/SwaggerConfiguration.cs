using System.Reflection;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerUI;

namespace AgentIntelligent.Presentation.Configuration;

public static class SwaggerConfiguration
{
    private const string DocName = "v1";

    // ── DI registration ────────────────────────────────────────────────────

    /// <summary>Registers Swashbuckle + OpenAPI document generation.</summary>
    public static IServiceCollection AddSwaggerDocs(this IServiceCollection services)
    {
        // Required for Swashbuckle to discover minimal-API endpoints
        services.AddEndpointsApiExplorer();

        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc(DocName, new OpenApiInfo
            {
                Title       = "AgentIntelligent API",
                Version     = "v1",
                Description = """
                    Demonstrates a Clean Architecture + CQRS agentic pipeline.

                    **How it works**
                    1. You submit a natural-language query via `POST /api/agent/query`.
                    2. The **Orchestrator** gathers context (rules, project structure, tools) and selects the best reasoning pattern.
                    3. The chosen **IReasoner** runs the query through the LLM (real or mock).
                    4. The `QuerySession` aggregate is persisted in the in-memory DAL.
                    5. A full trace — pattern chosen, context used, reasoning steps — is returned.

                    **Reasoning patterns**
                    | Pattern | Best for |
                    |---|---|
                    | `ChainOfThought` | Analytical / explanatory questions |
                    | `ReAct` | Queries needing tool calls (file search, DB) |
                    | `PlanAndExecute` | Multi-step implementation tasks |
                    | `Reflection` | Review / optimisation / quality improvement |
                    """,
                Contact = new OpenApiContact
                {
                    Name = "AgentIntelligent",
                    Url  = new Uri("https://github.com/VuNguyenPractical/AgenticArchitecture")
                }
            });

            // Pull <summary>, <remarks>, and <param> tags from the XML doc file
            var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
            var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
            if (File.Exists(xmlPath))
                options.IncludeXmlComments(xmlPath, includeControllerXmlComments: true);

            // Render enums as strings instead of integers
            options.UseInlineDefinitionsForEnums();

            // Disambiguate schema names when types share the same short name
            options.CustomSchemaIds(t => t.FullName?.Replace("+", ".") ?? t.Name);
        });

        return services;
    }

    // ── Middleware ─────────────────────────────────────────────────────────

    /// <summary>Adds Swagger JSON + Swagger UI to the middleware pipeline.</summary>
    public static WebApplication UseSwaggerDocs(this WebApplication app)
    {
        app.UseSwagger(options =>
        {
            options.RouteTemplate = "swagger/{documentName}/swagger.json";
        });

        app.UseSwaggerUI(options =>
        {
            options.SwaggerEndpoint($"/swagger/{DocName}/swagger.json", "AgentIntelligent v1");

            // Serve at /swagger (empty string = root; "swagger" = /swagger)
            options.RoutePrefix = "swagger";
            options.DocumentTitle = "AgentIntelligent — Agentic API";

            // UX tweaks
            options.DefaultModelRendering(ModelRendering.Example);
            options.DefaultModelsExpandDepth(-1);   // collapse schema section by default
            options.DisplayRequestDuration();        // show response time in ms
            options.EnableFilter();                  // add a filter/search box
            options.EnableDeepLinking();             // shareable anchor links per operation
            options.EnableTryItOutByDefault();       // open "Try it out" automatically
        });

        return app;
    }
}
