using System.Text.Json.Serialization;
using AgentIntelligent.Infrastructure;
using AgentIntelligent.McpServer.Tools;
using Microsoft.AspNetCore.Authentication.JwtBearer;

var builder = WebApplication.CreateBuilder(args);

// ── Serialize enums as strings ─────────────────────────────────────────────
builder.Services.ConfigureHttpJsonOptions(opts =>
    opts.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// ── Application + Infrastructure (shared with main API) ────────────────────
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

// ── OAuth 2.1 — Keycloak as Resource Server ────────────────────────────────
// The MCP server is a protected resource server.
// Claude.ai (or any MCP client) authenticates against Keycloak using OAuth 2.1 + PKCE
// and presents the resulting Bearer token here. We validate the JWT using
// Keycloak's OIDC discovery endpoint (.well-known/openid-configuration).
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        // Keycloak OIDC discovery endpoint for the configured realm
        options.Authority = builder.Configuration["Keycloak:Authority"];

        // The audience must match the client_id or the "aud" claim in the JWT.
        // For Keycloak resource-server clients, this is typically the client ID.
        options.Audience = builder.Configuration["Keycloak:Audience"];

        // Allow HTTP in development (Keycloak running in docker without TLS)
        options.RequireHttpsMetadata =
            !builder.Environment.IsDevelopment();

        options.TokenValidationParameters.ValidateIssuer = true;
        options.TokenValidationParameters.ValidateAudience = true;
        options.TokenValidationParameters.ValidateLifetime = true;
    });

builder.Services.AddAuthorization(opts =>
{
    // Default policy: any authenticated user with a valid Keycloak JWT
    opts.AddPolicy("McpAccess", policy =>
        policy.RequireAuthenticatedUser());
});

// ── MCP Server — Streamable HTTP transport ─────────────────────────────────
// Tools are plain classes; DI services are injected per-call via method parameters.
builder.Services
    .AddMcpServer()
    .WithHttpTransport()
    .WithTools<AgentQueryTools>()
    .WithTools<ProviderManagementTools>();

var app = builder.Build();

// ── Startup ────────────────────────────────────────────────────────────────
await DependencyInjection.MigrateAsync(app.Services);
await DependencyInjection.SeedProvidersAsync(app.Services);

app.UseAuthentication();
app.UseAuthorization();

// ── MCP endpoint — protected by Keycloak JWT ──────────────────────────────
// POST /mcp  → JSON-RPC request/response
// GET  /mcp  → SSE stream for server-initiated messages
app.MapMcp("/mcp")
   .RequireAuthorization("McpAccess");

// Health — public, no auth required
app.MapHealthChecks("/health");

app.Run();
