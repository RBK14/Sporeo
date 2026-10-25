using FluentAssertions;
using MassTransit;
using MassTransit.Testing;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Identity.Core.Profiles.Commands.DeleteUserProfile;
using Sporeo.Identity.Infrastructure.Profiles.Messaging;
using Sporeo.Identity.Messaging.Contracts.Events;

namespace Sporeo.Identity.Infrastructure.Tests.Profiles;

public sealed class UserDeletedConsumerTests : IAsyncLifetime
{
    private static readonly DateTimeOffset DeletedAt = new(2026, 10, 24, 12, 0, 0, TimeSpan.Zero);

    private readonly ISender _sender = Substitute.For<ISender>();
    private readonly Guid _userId = Guid.NewGuid();
    private ServiceProvider _provider = null!;
    private ITestHarness _harness = null!;

    public async Task InitializeAsync()
    {
        _provider = new ServiceCollection()
            .AddLogging()
            .AddSingleton(_sender)
            .AddMassTransitTestHarness(bus => bus.AddConsumer<UserDeletedConsumer>())
            .BuildServiceProvider(validateScopes: true);

        _harness = _provider.GetRequiredService<ITestHarness>();
        await _harness.Start();
    }

    public async Task DisposeAsync()
    {
        await _harness.Stop();
        await _provider.DisposeAsync();
    }

    [Fact]
    public async Task Consume_ShouldSendTheDeleteProfileCommandFromTheEvent()
    {
        _sender.Send(Arg.Any<DeleteUserProfileCommand>(), Arg.Any<CancellationToken>()).Returns(Result.Success());

        await PublishAsync();

        await _sender.Received(1).Send(new DeleteUserProfileCommand(_userId), Arg.Any<CancellationToken>());
        (await _harness.Published.Any<Fault<UserDeletedIntegrationEvent>>()).Should().BeFalse();
    }

    [Fact]
    public async Task Consume_WhenCommandThrows_ShouldFault()
    {
        // A database failure has to reach MassTransit, so the retry policy and the _error queue take over.
        _sender.Send(Arg.Any<DeleteUserProfileCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new TimeoutException("The database did not answer."));

        await PublishAsync();

        (await _harness.Published.Any<Fault<UserDeletedIntegrationEvent>>()).Should().BeTrue();
    }

    [Fact]
    public async Task Consume_WhenCommandFails_ShouldFault()
    {
        // A failed result must not be acknowledged silently, or the profile of a deleted account would stay.
        _sender.Send(Arg.Any<DeleteUserProfileCommand>(), Arg.Any<CancellationToken>())
            .Returns(Result.Failure(new Error("Profile.Test", "Test failure.")));

        await PublishAsync();

        (await _harness.Published.Any<Fault<UserDeletedIntegrationEvent>>()).Should().BeTrue();
    }

    private async Task PublishAsync()
    {
        await _harness.Bus.Publish(new UserDeletedIntegrationEvent(_userId, DeletedAt));

        (await _harness.GetConsumerHarness<UserDeletedConsumer>().Consumed.Any<UserDeletedIntegrationEvent>())
            .Should().BeTrue();
    }
}
