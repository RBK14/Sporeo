using FluentAssertions;
using MassTransit;
using MassTransit.Testing;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Sporeo.Identity.Core.Profiles;
using Sporeo.Identity.Core.Profiles.Abstractions;
using Sporeo.Identity.Core.Profiles.Model;
using Sporeo.Identity.Infrastructure.Profiles.Messaging;
using Sporeo.Identity.Messaging.Contracts.Events;

namespace Sporeo.Identity.Infrastructure.Tests.Profiles;

public sealed class UserRegisteredConsumerTests : IAsyncLifetime
{
    private static readonly DateTimeOffset RegisteredAt = new(2026, 10, 20, 12, 0, 0, TimeSpan.Zero);

    private readonly IUserProfileStore _profileStore = Substitute.For<IUserProfileStore>();
    private readonly Guid _userId = Guid.NewGuid();
    private ServiceProvider _provider = null!;
    private ITestHarness _harness = null!;

    public async Task InitializeAsync()
    {
        _provider = new ServiceCollection()
            .AddLogging()
            .AddSingleton(_profileStore)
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
    public async Task Consume_ShouldCreateProfileFromTheEvent()
    {
        _profileStore.TryCreateAsync(Arg.Any<UserProfile>(), Arg.Any<CancellationToken>()).Returns(true);

        await PublishAsync();

        await _profileStore.Received(1).TryCreateAsync(
            Arg.Is<UserProfile>(profile =>
                profile.UserId == _userId
                && profile.DisplayName == "Player One"
                && profile.CreatedAt == RegisteredAt
                && profile.UpdatedAt == RegisteredAt),
            Arg.Any<CancellationToken>());
        (await _harness.Published.Any<Fault<UserRegisteredIntegrationEvent>>()).Should().BeFalse();
    }

    [Fact]
    public async Task Consume_WhenProfileAlreadyExists_ShouldSucceed()
    {
        _profileStore.TryCreateAsync(Arg.Any<UserProfile>(), Arg.Any<CancellationToken>()).Returns(false);

        await PublishAsync();

        (await _harness.Published.Any<Fault<UserRegisteredIntegrationEvent>>()).Should().BeFalse();
    }

    [Fact]
    public async Task Consume_WhenStoreFails_ShouldFault()
    {
        // A database failure has to reach MassTransit, so the retry policy and the _error queue take over.
        _profileStore.TryCreateAsync(Arg.Any<UserProfile>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new TimeoutException("The database did not answer."));

        await PublishAsync();

        (await _harness.Published.Any<Fault<UserRegisteredIntegrationEvent>>()).Should().BeTrue();
    }

    [Fact]
    public async Task Consume_WithTooLongDisplayName_ShouldCreateProfileWithShortenedName()
    {
        // Saving a name longer than the column would fail on every retry and leave the account without a profile.
        _profileStore.TryCreateAsync(Arg.Any<UserProfile>(), Arg.Any<CancellationToken>()).Returns(true);

        await PublishAsync(new string('a', UserProfileRules.DisplayNameMaxLength + 10));

        await _profileStore.Received(1).TryCreateAsync(
            Arg.Is<UserProfile>(profile => profile.DisplayName == new string('a', UserProfileRules.DisplayNameMaxLength)),
            Arg.Any<CancellationToken>());
        (await _harness.Published.Any<Fault<UserRegisteredIntegrationEvent>>()).Should().BeFalse();
    }

    [Fact]
    public async Task Consume_WithBlankDisplayName_ShouldCreateProfileWithFallbackName()
    {
        _profileStore.TryCreateAsync(Arg.Any<UserProfile>(), Arg.Any<CancellationToken>()).Returns(true);

        await PublishAsync("   ");

        var expected = UserProfileDisplayName.FallbackPrefix + _userId.ToString("N")[..4];
        await _profileStore.Received(1).TryCreateAsync(
            Arg.Is<UserProfile>(profile => profile.DisplayName == expected),
            Arg.Any<CancellationToken>());
        (await _harness.Published.Any<Fault<UserRegisteredIntegrationEvent>>()).Should().BeFalse();
    }

    private async Task PublishAsync(string displayName = "Player One")
    {
        await _harness.Bus.Publish(
            new UserRegisteredIntegrationEvent(_userId, "player@sporeo.local", displayName, RegisteredAt));

        (await _harness.GetConsumerHarness<UserRegisteredConsumer>().Consumed.Any<UserRegisteredIntegrationEvent>())
            .Should().BeTrue();
    }
}
