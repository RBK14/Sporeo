// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using NSubstitute;
using Sporeo.BuildingBlocks.Application.Messaging;
using Sporeo.Fixtures.Application.Catalogs.Commands.RequestCatalogRefresh;
using Sporeo.Fixtures.Application.Catalogs.Refresh;

namespace Sporeo.Fixtures.Application.Tests.Catalogs.Commands;

public sealed class RequestCatalogRefreshCommandHandlerTests
{
    private readonly IEventBus _eventBus = Substitute.For<IEventBus>();

    [Fact]
    public async Task Handle_ShouldSendTheRequestWithItsIdentifierAsTheMessageIdentifier()
    {
        var result = await new RequestCatalogRefreshCommandHandler(_eventBus)
            .Handle(new RequestCatalogRefreshCommand(), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        var call = _eventBus.ReceivedCalls().Should().ContainSingle().Subject;
        var message = call.GetArguments()[0].Should().BeOfType<CatalogRefreshRequestedMessage>().Subject;
        call.GetArguments()[1].Should().Be(message.RequestId);
        message.RequestId.Should().NotBeEmpty();
    }
}
