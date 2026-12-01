// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Net.Http.Headers;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Sporeo.Testing.AspNetCore;

namespace Sporeo.Gateway.Tests.Infrastructure;

/// <summary>
/// The gateway in front of three <see cref="EchoBackend"/> services. The backends are handed to it the way Aspire does,
/// through the service discovery settings of each resource, so the clusters keep their addresses from appsettings.json.
/// The gateway validates the tokens of <see cref="Tokens"/>, whose issuer and key replace the discovery document.
/// </summary>
public class GatewayApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string IdentityApi = "identity-api";
    public const string FixturesApi = "fixtures-api";
    public const string LocationApi = "location-api";

    private readonly List<EchoBackend> _backends = [];

    /// <summary>
    /// Gets the settings a derived factory adds on top of the backends.
    /// </summary>
    protected virtual IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>();

    /// <summary>
    /// Gets the issuer of the access tokens the gateway accepts.
    /// </summary>
    public TestAccessTokens Tokens { get; } = new();

    /// <summary>
    /// Gets the backend that stands in for <paramref name="service"/>.
    /// </summary>
    public EchoBackend Backend(string service) => _backends.Single(backend => backend.Service == service);

    /// <summary>
    /// Gets every request the backends received.
    /// </summary>
    public IEnumerable<EchoResponse> ReceivedRequests => _backends.SelectMany(backend => backend.Requests);

    /// <summary>
    /// Creates a client that sends <paramref name="token"/> as its bearer token.
    /// </summary>
    public HttpClient CreateClient(string token)
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        return client;
    }

    public async Task InitializeAsync()
    {
        foreach (var service in new[] { IdentityApi, FixturesApi, LocationApi })
        {
            _backends.Add(await EchoBackend.StartAsync(service));
        }
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        foreach (var backend in _backends)
        {
            builder.UseSetting($"services:{backend.Service}:http:0", backend.Address);
        }

        builder.UseSetting("Authentication:Jwt:Authority", TestAccessTokens.Issuer);

        foreach (var (key, value) in Settings)
        {
            builder.UseSetting(key, value);
        }

        builder.ConfigureTestServices(services =>
        {
            services.AddTestRemoteIpAddress();

            // Runs after the building blocks configure JwtBearer and before it reads the authority: the static
            // configuration replaces the discovery document.
            services.Configure<JwtBearerOptions>(
                JwtBearerDefaults.AuthenticationScheme,
                options => options.Configuration = Tokens.Configuration);
        });
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await DisposeAsync();

        foreach (var backend in _backends)
        {
            await backend.DisposeAsync();
        }

        Tokens.Dispose();
    }
}
