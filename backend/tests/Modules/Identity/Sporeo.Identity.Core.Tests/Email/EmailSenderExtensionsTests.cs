// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Sporeo.Identity.Core.Accounts.Emails;
using Sporeo.Identity.Core.Email;
using Sporeo.Identity.Core.Email.Abstractions;
using Sporeo.Identity.Core.Email.Model;

namespace Sporeo.Identity.Core.Tests.Email;

public sealed class EmailSenderExtensionsTests
{
    private static readonly EmailMessage Message =
        AccountDeletedEmail.Create(new EmailRecipient(Guid.NewGuid(), "player@sporeo.local"));

    private readonly IEmailSender _sender = Substitute.For<IEmailSender>();

    [Fact]
    public async Task TrySendAsync_ShouldReturnTrue_WhenTheEmailIsSent()
    {
        var sent = await _sender.TrySendAsync(Message, CancellationToken.None);

        sent.Should().BeTrue();
        await _sender.Received(1).SendAsync(Message, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task TrySendAsync_ShouldReturnFalse_WhenTheDeliveryFails()
    {
        _sender.SendAsync(Message, Arg.Any<CancellationToken>())
            .ThrowsAsync(new EmailDeliveryException(Message.Kind, Message.To.UserId));

        var sent = await _sender.TrySendAsync(Message, CancellationToken.None);

        sent.Should().BeFalse();
    }

    [Fact]
    public async Task TrySendAsync_ShouldPropagateOtherExceptions()
    {
        _sender.SendAsync(Message, Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("boom"));

        var act = () => _sender.TrySendAsync(Message, CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>();
    }
}
