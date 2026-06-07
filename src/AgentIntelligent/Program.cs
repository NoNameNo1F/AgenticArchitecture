using System.Text.Json.Serialization;
using AgentIntelligent.Infrastructure;
using AgentIntelligent.Presentation.Auth;
using AgentIntelligent.Presentation.Configuration;
using AgentIntelligent.Presentation.Endpoints;
using AgentIntelligent.Presentation.Middleware;
using Microsoft.AspNetCore.Authentication;

var builder = WebApplication.CreateBuilder(args);

// Serialize enums as strings throughout the API (e.g. ModelCapability, ProviderType)
builder.Services.ConfigureHttpJsonOptions(opts =>
    opts.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddSwaggerDocs();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddCors(opts => opts.AddDefaultPolicy(policy =>
    policy
        .WithOrigins(
            "http://localhost:3000",  // Next.js dev server
            "http://webapp:3000")     // Docker Compose service name
        .AllowAnyHeader()
        .AllowAnyMethod()));

// ── API key authentication ─────────────────────────────────────────────────
builder.Services
    .AddAuthentication("ApiKey")
    .AddScheme<AuthenticationSchemeOptions, ApiKeyAuthenticationHandler>("ApiKey", _ => { });

builder.Services.AddAuthorization();

var app = builder.Build();

// ── Run EF migrations (no-op when using in-memory repos) ──────────────────
await DependencyInjection.MigrateAsync(app.Services);

// ── Seed LLM providers on startup ─────────────────────────────────────────
await DependencyInjection.SeedProvidersAsync(app.Services);

app.UseSwaggerDocs();
app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseHttpsRedirection();
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks("/health");
app.MapAgentEndpoints();
app.MapChatEndpoints();
app.MapProviderEndpoints();
app.MapMcpEndpoints();

app.Run();
