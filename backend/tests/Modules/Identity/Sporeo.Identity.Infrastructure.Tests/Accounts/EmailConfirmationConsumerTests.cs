using FluentAssertions;
using MassTransit;
using MassTransit.Testing;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Identity.Core.Email;
using Sporeo.Identity.Core.EmailConfirmation.Commands.SendEmailConfirmation;
using Sporeo.Identity.Core.EmailConfirmation.Emails;
using Sporeo.Identity.Infrastructure.Accounts.Messaging;
using Sporeo.Identity.Messaging.Contracts.Events;

namespace Sporeo.Identity.Infrastructure.Tests.Accounts;

public sealed class EmailConfirmationConsumerTests : IAsyncLifetime
{
    private readonly ISender _sender = Substitute.For<ISender>();
    private readonly Guid _userId = Guid.NewGuid();
    private ServiceProvider _provider = null!;
    private ITestHarness _harness = null!;

    public async Task InitializeAsync()
    {
        _provider = new ServiceCollection()
            .AddLogging()
            .AddSingleton(_sender)
            .AddMassTransitTestHarness(bus => bus.AddConsumer<EmailConfirmationConsumer>())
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
    public async Task Consume_ShouldSendTheConfirmationCommandForTheAccount()
    {
        _sender.Send(Arg.Any<SendEmailConfirmationCommand>(), Arg.Any<CancellationToken>()).Returns(Result.Success());

        await PublishAsync();

        await _sender.Received(1).Send(new SendEmailConfirmationCommand(_userId), Arg.Any<CancellationToken>());
        (await _harness.Published.Any<Fault<UserRegisteredIntegrationEvent>>()).Should().BeFalse();
    }

    [Fact]
    public async Task Consume_WhenDeliveryFails_ShouldFault()
    {
        // A mail server failure has to reach MassTransit, so the retry policy and the _error queue take over.
        _sender.Send(Arg.Any<SendEmailConfirmationCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new EmailDeliveryException(EmailConfirmationEmail.Kind, _userId));

        await PublishAsync();

        (await _harness.Published.Any<Fault<UserRegisteredIntegrationEvent>>()).Should().BeTrue();
    }

    [Fact]
    public async Task Consume_WhenCommandFails_ShouldFault()
    {
        _sender.Send(Arg.Any<SendEmailConfirmationCommand>(), Arg.Any<CancellationToken>())
            .Returns(Result.Failure(new Error("Account.Test", "Test failure.")));

        await PublishAsync();

        (await _harness.Published.Any<Fault<UserRegisteredIntegrationEvent>>()).Should().BeTrue();
    }

    private async Task PublishAsync()
    {
        await _harness.Bus.Publish(
            new UserRegisteredIntegrationEvent(_userId, "player@sporeo.local", "Player One", DateTimeOffset.UtcNow));

        (await _harness.GetConsumerHarness<EmailConfirmationConsumer>().Consumed.Any<UserRegisteredIntegrationEvent>())
            .Should().BeTrue();
    }
}
