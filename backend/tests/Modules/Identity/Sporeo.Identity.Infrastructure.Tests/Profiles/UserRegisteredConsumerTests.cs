using FluentAssertions;
using MassTransit;
using MassTransit.Testing;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Identity.Core.Profiles.Commands.CreateUserProfile;
using Sporeo.Identity.Infrastructure.Profiles.Messaging;
using Sporeo.Identity.Messaging.Contracts.Events;

namespace Sporeo.Identity.Infrastructure.Tests.Profiles;

public sealed class UserRegisteredConsumerTests : IAsyncLifetime
{
    private static readonly DateTimeOffset RegisteredAt = new(2026, 10, 20, 12, 0, 0, TimeSpan.Zero);

    private readonly ISender _sender = Substitute.For<ISender>();
    private readonly Guid _userId = Guid.NewGuid();
    private ServiceProvider _provider = null!;
    private ITestHarness _harness = null!;

    public async Task InitializeAsync()
    {
        _provider = new ServiceCollection()
            .AddLogging()
            .AddSingleton(_sender)
            .AddMassTransitTestHarness(bus => bus.AddConsumer<UserRegisteredConsumer>())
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
    public async Task Consume_ShouldSendTheCreateProfileCommandFromTheEvent()
    {
        _sender.Send(Arg.Any<CreateUserProfileCommand>(), Arg.Any<CancellationToken>()).Returns(Result.Success());

        await PublishAsync();

        await _sender.Received(1).Send(
            new CreateUserProfileCommand(_userId, "Player One", RegisteredAt),
            Arg.Any<CancellationToken>());
        (await _harness.Published.Any<Fault<UserRegisteredIntegrationEvent>>()).Should().BeFalse();
    }

    [Fact]
    public async Task Consume_WhenCommandThrows_ShouldFault()
    {
        // A database failure has to reach MassTransit, so the retry policy and the _error queue take over.
        _sender.Send(Arg.Any<CreateUserProfileCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new TimeoutException("The database did not answer."));

        await PublishAsync();

        (await _harness.Published.Any<Fault<UserRegisteredIntegrationEvent>>()).Should().BeTrue();
    }

    [Fact]
    public async Task Consume_WhenCommandFails_ShouldFault()
    {
        // A failed result must not be acknowledged silently, or the account would stay without a profile.
        _sender.Send(Arg.Any<CreateUserProfileCommand>(), Arg.Any<CancellationToken>())
            .Returns(Result.Failure(new Error("Profile.Test", "Test failure.")));

        await PublishAsync();

        (await _harness.Published.Any<Fault<UserRegisteredIntegrationEvent>>()).Should().BeTrue();
    }

    private async Task PublishAsync()
    {
        await _harness.Bus.Publish(
            new UserRegisteredIntegrationEvent(_userId, "player@sporeo.local", "Player One", RegisteredAt));

        (await _harness.GetConsumerHarness<UserRegisteredConsumer>().Consumed.Any<UserRegisteredIntegrationEvent>())
            .Should().BeTrue();
    }
}
