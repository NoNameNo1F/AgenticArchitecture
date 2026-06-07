using System.Net;
using System.Text.Encodings.Web;
using AgentIntelligent.Presentation.Auth;
using FluentAssertions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace AgenticArchitecture.Tests.Auth;

/// <summary>
/// Tests for ApiKeyAuthenticationHandler using an in-process TestServer.
/// </summary>
public sealed class ApiKeyAuthenticationHandlerTests : IAsyncLifetime
{
    private IHost? _host;
    private HttpClient? _client;

    private static IHost BuildHost(string? configuredKeys)
    {
        var inMemoryConfig = new Dictionary<string, string?>();
        if (configuredKeys is not null)
            inMemoryConfig["Agent:ApiKeys"] = configuredKeys;

        return new HostBuilder()
            .ConfigureAppConfiguration(cfg => cfg.AddInMemoryCollection(inMemoryConfig))
            .ConfigureWebHost(webBuilder =>
            {
                webBuilder.UseTestServer();
                webBuilder.ConfigureServices(services =>
                {
                    services.AddAuthentication("ApiKey")
                            .AddScheme<AuthenticationSchemeOptions, ApiKeyAuthenticationHandler>(
                                "ApiKey", _ => { });
                    services.AddAuthorization();
                });
                webBuilder.Configure(app =>
                {
                    app.UseAuthentication();
                    app.Run(async ctx =>
                    {
                        // Protect the endpoint manually — mirrors what RequireAuthorization() does
                        if (ctx.User.Identity?.IsAuthenticated != true)
                        {
                            await ctx.ChallengeAsync("ApiKey");
                            return;
                        }
                        ctx.Response.StatusCode = 200;
                    });
                });
            })
            .Build();
    }

    public async Task InitializeAsync()
    {
        _host   = BuildHost("valid-key-1,valid-key-2");
        await _host.StartAsync();
        _client = _host.GetTestClient();
    }

    public async Task DisposeAsync()
    {
        if (_host is not null) await _host.StopAsync();
        _host?.Dispose();
        _client?.Dispose();
    }

    [Fact]
    public async Task MissingApiKey_Returns401()
    {
        var response = await _client!.GetAsync("/");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task WrongApiKey_Returns401()
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/");
        request.Headers.Add("X-Api-Key", "wrong-key");

        var response = await _client!.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task ValidApiKey_Returns200()
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/");
        request.Headers.Add("X-Api-Key", "valid-key-1");

        var response = await _client!.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task SecondValidKey_Also_Returns200()
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/");
        request.Headers.Add("X-Api-Key", "valid-key-2");

        var response = await _client!.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task EmptyApiKeysConfig_AllKeysRejected()
    {
        using var host = BuildHost(configuredKeys: "");
        await host.StartAsync();
        using var client = host.GetTestClient();

        var request = new HttpRequestMessage(HttpMethod.Get, "/");
        request.Headers.Add("X-Api-Key", "any-key");

        var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task NullApiKeysConfig_AllKeysRejected()
    {
        // No "Agent:ApiKeys" key set at all
        using var host = BuildHost(configuredKeys: null);
        await host.StartAsync();
        using var client = host.GetTestClient();

        var request = new HttpRequestMessage(HttpMethod.Get, "/");
        request.Headers.Add("X-Api-Key", "any-key");

        var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Unauthorized_ResponseContainsWwwAuthenticateHeader()
    {
        var response = await _client!.GetAsync("/");

        response.Headers.WwwAuthenticate.ToString().Should().Be("ApiKey");
    }
}
