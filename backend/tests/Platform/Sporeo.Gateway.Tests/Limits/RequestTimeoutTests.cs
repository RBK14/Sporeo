// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Timeouts;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Sporeo.Gateway.Errors;
using Sporeo.Gateway.Tests.Infrastructure;
using Sporeo.Testing.Logging;

namespace Sporeo.Gateway.Tests.Limits;

// The short default applies only to the requests these tests delay on purpose, so a busy test run cannot time out
// the others.
public sealed class RequestTimeoutTests(RequestTimeoutTests.ShortTimeoutGatewayFactory factory)
    : IClassFixture<RequestTimeoutTests.ShortTimeoutGatewayFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task ServiceThatAnswersTooLate_ShouldReturnGatewayTimeoutAndLogIt()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/sports?secret=1");
        request.Headers.Add(EchoBackend.DelayHeader, "30000");

        using var response = await _client.SendAsync(request);

        await response.ShouldBeProblemAsync(HttpStatusCode.GatewayTimeout, "Gateway.Timeout");
        // YARP takes the timeout for a cancelled request and logs it below Warning, so the gateway logs it itself.
        var entry = TimeoutEntries("/api/v1/sports").Should().ContainSingle().Subject;
        entry.Level.Should().Be(LogLevel.Warning);
        entry.Message.Should().Contain("fixtures-sports")
            .And.Contain("GET /api/v1/sports")
            .And.Contain(factory.Backend(GatewayApiFactory.FixturesApi).Address)
            .And.NotContain("secret");
    }

    [Fact]
    public async Task RouteWithItsOwnTimeout_ShouldWaitLongerThanTheDefault()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/venues/nearby");
        request.Headers.Add(EchoBackend.DelayHeader, "2000");

        using var response = await _client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var echo = await response.Content.ReadFromJsonAsync<EchoResponse>();
        echo!.Service.Should().Be(GatewayApiFactory.FixturesApi);
    }

    [Fact]
    public async Task TimeoutBeforeTheProxy_ShouldBeDescribedWithProblemDetailsAndLogged()
    {
        // A timeout outside the proxy, e.g. while JwtBearer reads discovery, is written by the policy itself.
        var policy = factory.Services.GetRequiredService<IOptions<RequestTimeoutOptions>>().Value.DefaultPolicy!;
        var context = new DefaultHttpContext { RequestServices = factory.Services };
        context.Request.Method = "GET";
        context.Request.Path = "/api/v1/me/profile";
        context.Request.QueryString = new QueryString("?secret=1");
        context.Request.Headers.Accept = "application/json";
        context.Response.Body = new MemoryStream();

        await policy.WriteTimeoutResponse!(context);

        context.Response.StatusCode.Should().Be(StatusCodes.Status504GatewayTimeout);
        context.Response.ContentType.Should().Be("application/problem+json");
        context.Response.Body.Position = 0;
        var problem = await JsonSerializer.DeserializeAsync<ProblemDetails>(
            context.Response.Body,
            JsonSerializerOptions.Web);
        problem!.Status.Should().Be(StatusCodes.Status504GatewayTimeout);
        var entry = TimeoutEntries("/api/v1/me/profile").Should().ContainSingle().Subject;
        entry.Level.Should().Be(LogLevel.Warning);
        entry.Message.Should().Be("GET /api/v1/me/profile timed out before it was forwarded.");
    }

    // The factory is shared by the tests of the class, so each one picks the entries of its own path.
    private IEnumerable<LogEntry> TimeoutEntries(string path) =>
        factory.Logs.Entries.Where(entry =>
            entry.Category == GatewayLog.TimeoutsCategory && entry.Message.Contains(path));

    public sealed class ShortTimeoutGatewayFactory : GatewayApiFactory
    {
        public CapturingLoggerProvider Logs { get; } = new();

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.ConfigureLogging(logging => logging.AddProvider(Logs));
        }

        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
        {
            ["Limits:RequestTimeout"] = "00:00:01",
            ["ReverseProxy:Routes:fixtures-venues:Timeout"] = "00:00:30"
        };
    }
}
