using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace AgentIntelligent.Presentation.Auth;

/// <summary>
/// ASP.NET Core authentication handler for the "ApiKey" scheme.
/// Reads the <c>X-Api-Key</c> header and validates it against the configured key set.
/// Configuration: <c>Agent:ApiKeys</c> — comma-separated list of valid keys.
/// Missing or empty configuration means fail-secure (all requests are rejected).
/// </summary>
public sealed class ApiKeyAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    IConfiguration configuration)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    private const string HeaderName  = "X-Api-Key";
    // Query parameter name used by EventSource clients that cannot set headers.
    private const string QueryParam  = "token";
    private const string SchemeName  = "ApiKey";

    private HashSet<string> ValidKeys =>
        (configuration["Agent:ApiKeys"] ?? "")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToHashSet(StringComparer.Ordinal);

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        // Prefer the header; fall back to ?token= for SSE/EventSource callers.
        // Both paths go through the same cryptographic validation — the raw string
        // is NEVER used as an identity without first being verified against ValidKeys.
        string? providedKey = null;

        if (Request.Headers.TryGetValue(HeaderName, out var keyValues))
            providedKey = keyValues.ToString();
        else if (Request.Query.TryGetValue(QueryParam, out var queryValues))
            providedKey = queryValues.ToString();

        if (string.IsNullOrWhiteSpace(providedKey) || !ValidKeys.Contains(providedKey))
            return Task.FromResult(AuthenticateResult.Fail("Invalid or missing API key."));

        // Use a stable hash of the validated key as the subject identifier so that
        // different API keys produce distinct, stable user identities.
        var userId = $"apikey:{Convert.ToHexString(
            System.Security.Cryptography.SHA256.HashData(
                System.Text.Encoding.UTF8.GetBytes(providedKey)))[..16]}";

        var claims = new[]
        {
            new Claim(ClaimTypes.Name,             userId),
            new Claim(ClaimTypes.NameIdentifier,   userId),  // allows GetSub() to return a value
            new Claim("sub",                        userId)
        };
        var identity  = new ClaimsIdentity(claims, SchemeName);
        var principal = new ClaimsPrincipal(identity);
        var ticket    = new AuthenticationTicket(principal, SchemeName);

        return Task.FromResult(AuthenticateResult.Success(ticket));
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.StatusCode  = StatusCodes.Status401Unauthorized;
        Response.Headers.WWWAuthenticate = SchemeName;
        return Response.WriteAsJsonAsync(new
        {
            type    = "AuthenticationError",
            message = "Invalid or missing API key"
        });
    }
}
