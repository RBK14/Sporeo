// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Net;
using System.Net.Sockets;
using FluentAssertions;
using Sporeo.Gateway.Tests.Infrastructure;

namespace Sporeo.Gateway.Tests.Proxy;

public sealed class ForwarderErrorTests(ForwarderErrorTests.UnreachableLocationGatewayFactory factory)
    : IClassFixture<ForwarderErrorTests.UnreachableLocationGatewayFactory>
{
    private const string UnreachablePath = "/api/v1/locations/autocomplete";

    [Fact]
    public async Task ServiceThatCannotBeReached_ShouldReturnBadGateway()
    {
        using var response = await factory.CreateClient().GetAsync(UnreachablePath);

        await response.ShouldBeProblemAsync(HttpStatusCode.BadGateway, "Gateway.BadGateway");
    }

    [Fact]
    public async Task ServiceThatCannotBeReached_ShouldReturnBadGatewayWithoutABody_WhenTheClientAcceptsNoJson()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, UnreachablePath);
        request.Headers.Add("Accept", "text/plain");

        using var response = await factory.CreateClient().SendAsync(request);

        // The status code pages are off for proxied requests, so the status comes alone.
        response.StatusCode.Should().Be(HttpStatusCode.BadGateway);
        (await response.Content.ReadAsByteArrayAsync()).Should().BeEmpty();
    }

    /// <summary>
    /// The location cluster points at a loopback port that is bound but never listens: connections are refused,
    /// and no other process can take the port while the tests run.
    /// </summary>
    public sealed class UnreachableLocationGatewayFactory : GatewayApiFactory
    {
        private readonly Socket _closedPort = BindClosedPort();

        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
        {
            [$"services:{LocationApi}:http:0"] = $"http://{_closedPort.LocalEndPoint}"
        };

        public override async ValueTask DisposeAsync()
        {
            await base.DisposeAsync();
            _closedPort.Dispose();
        }

        private static Socket BindClosedPort()
        {
            var socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            socket.Bind(new IPEndPoint(IPAddress.Loopback, 0));

            return socket;
        }
    }
}
