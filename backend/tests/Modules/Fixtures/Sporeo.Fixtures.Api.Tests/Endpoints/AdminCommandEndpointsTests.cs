// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using MediatR;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Sporeo.BuildingBlocks.Api.Authentication;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Leagues.Commands.CreateLeague;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;

namespace Sporeo.Fixtures.Api.Tests.Endpoints;

// The endpoints build the commands from the requests themselves; these tests pin what reaches the sender.
public sealed class AdminCommandEndpointsTests : IClassFixture<FixturesApiFactory>
{
    private readonly FixturesApiFactory _factory;

    public AdminCommandEndpointsTests(FixturesApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task CreateLeague_ShouldSendTheCommandBuiltFromTheRequest()
    {
        var sportId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var leagueId = LeagueId.New();
        var sender = new CapturingSender(Result.Success(leagueId));

        var client = _factory
            .WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<ISender>();
                services.AddSingleton<ISender>(sender);
            }))
            .CreateClient();
        client.DefaultRequestHeaders.Add(TestAuthenticationHandler.RolesHeader, AuthorizationPolicies.AdminRole);

        var response = await client.PostAsJsonAsync(
            "/api/v1/admin/leagues",
            new { sportId, name = "Ekstraklasa", country = "Poland" });

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        response.Headers.Location!.ToString().Should().Be($"/api/v1/admin/leagues/{leagueId.Value}");
        sender.Request.Should().Be(new CreateLeagueCommand(SportId.FromValue(sportId), "Ekstraklasa", "Poland"));
    }

    private sealed class CapturingSender(object response) : ISender
    {
        public object? Request { get; private set; }

        public Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default)
        {
            Request = request;
            return Task.FromResult((TResponse)response);
        }

        public Task Send<TRequest>(TRequest request, CancellationToken cancellationToken = default)
            where TRequest : IRequest => throw new NotSupportedException();

        public Task<object?> Send(object request, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public IAsyncEnumerable<TResponse> CreateStream<TResponse>(
            IStreamRequest<TResponse> request,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public IAsyncEnumerable<object?> CreateStream(object request, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }
}
