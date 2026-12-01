// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Net.Sockets;
using FluentAssertions;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Sporeo.Identity.Core.Email;
using Sporeo.Identity.Core.Email.Model;
using Sporeo.Identity.Infrastructure.Configuration;
using Sporeo.Identity.Infrastructure.Email;
using Sporeo.Testing.Logging;

namespace Sporeo.Identity.Infrastructure.Tests.Email;

public sealed class SmtpEmailSenderTests
{
    private const string Address = "player@sporeo.local";
    private static readonly Guid UserId = Guid.Parse("a1b2c3d4-0000-0000-0000-000000000002");

    private readonly ISmtpClient _client = Substitute.For<ISmtpClient>();
    private readonly CapturingLoggerProvider _logs = new();
    private MimeMessage? _sent;
    private bool _connected;

    public SmtpEmailSenderTests()
    {
        _client.IsConnected.Returns(_ => _connected);
        _client.ConnectAsync(Arg.Any<string>(), Arg.Any<int>(), Arg.Any<SecureSocketOptions>(), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask)
            .AndDoes(_ => _connected = true);
        _client.SendAsync(Arg.Do<MimeMessage>(message => _sent = message), Arg.Any<CancellationToken>(), Arg.Any<ITransferProgress>())
            .Returns("OK");
    }

    [Fact]
    public async Task SendAsync_ShouldSendTheMessageWithBothBodies()
    {
        await CreateSender().SendAsync(CreateMessage());

        _sent.Should().NotBeNull();
        _sent!.Subject.Should().Be("Reset your password");
        _sent.From.Mailboxes.Should().ContainSingle()
            .Which.Should().Match<MailboxAddress>(sender => sender.Address == "no-reply@sporeo.app" && sender.Name == "Sporeo");
        _sent.To.Mailboxes.Should().ContainSingle().Which.Address.Should().Be(Address);
        _sent.TextBody.Should().Be("Plain text");
        _sent.HtmlBody.Should().Be("<p>Html</p>");
    }

    [Fact]
    public async Task SendAsync_ShouldConnectWithTheOptionsAndTimeout()
    {
        await CreateSender().SendAsync(CreateMessage());

        _client.Timeout.Should().Be(5000);
        await _client.Received(1).ConnectAsync("smtp.sporeo.test", 2525, SecureSocketOptions.StartTls, Arg.Any<CancellationToken>());
        await _client.Received(1).DisconnectAsync(true, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SendAsync_WithoutUser_ShouldNotAuthenticate()
    {
        await CreateSender().SendAsync(CreateMessage());

        await _client.DidNotReceive().AuthenticateAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SendAsync_WithUser_ShouldAuthenticate()
    {
        await CreateSender(user: "mailer", password: "secret").SendAsync(CreateMessage());

        await _client.Received(1).AuthenticateAsync("mailer", "secret", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SendAsync_ShouldLogTheKindAndUserIdWithoutTheAddress()
    {
        await CreateSender().SendAsync(CreateMessage());

        _logs.Entries.Should().ContainSingle(entry => entry.Level == LogLevel.Information)
            .Which.Message.Should().Contain("PasswordReset").And.Contain(UserId.ToString());
        _logs.Entries.Should().NotContain(entry => entry.Message.Contains(Address));
    }

    // RCPT TO rejections quote the mailbox, so the failure must not keep it, neither in the message nor as inner.
    [Fact]
    public async Task SendAsync_WhenTheServerRejectsTheRecipient_ShouldThrowWithoutTheAddress()
    {
        _client.SendAsync(Arg.Any<MimeMessage>(), Arg.Any<CancellationToken>(), Arg.Any<ITransferProgress>())
            .ThrowsAsync(new SmtpCommandException(
                SmtpErrorCode.RecipientNotAccepted,
                SmtpStatusCode.MailboxUnavailable,
                new MailboxAddress(string.Empty, Address),
                $"<{Address}>: mailbox unavailable"));

        var send = () => CreateSender().SendAsync(CreateMessage());

        var exception = (await send.Should().ThrowAsync<EmailDeliveryException>()).Which;
        exception.InnerException.Should().BeNull();
        exception.Message.Should().NotContain(Address).And.Contain(UserId.ToString());
        exception.Kind.Should().Be("PasswordReset");
        exception.UserId.Should().Be(UserId);
        _logs.Entries.Should().ContainSingle(entry => entry.Level == LogLevel.Warning)
            .Which.Should().Match<LogEntry>(entry =>
                entry.Exception == null && !entry.Message.Contains(Address));
        await _client.Received(1).DisconnectAsync(true, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SendAsync_WhenTheServerCannotBeReached_ShouldThrowWithTheConnectionFailure()
    {
        var failure = new SocketException((int)SocketError.ConnectionRefused);
        _client.ConnectAsync(Arg.Any<string>(), Arg.Any<int>(), Arg.Any<SecureSocketOptions>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(failure);
        // The callback set up for a successful connection still runs, but a refused connection stays closed.
        _client.IsConnected.Returns(false);

        var send = () => CreateSender().SendAsync(CreateMessage());

        (await send.Should().ThrowAsync<EmailDeliveryException>()).Which.InnerException.Should().BeSameAs(failure);
        await _client.DidNotReceive().DisconnectAsync(Arg.Any<bool>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SendAsync_WhenCanceled_ShouldThrowOperationCanceled()
    {
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();
        _client.ConnectAsync(Arg.Any<string>(), Arg.Any<int>(), Arg.Any<SecureSocketOptions>(), cancellation.Token)
            .ThrowsAsync(new OperationCanceledException(cancellation.Token));

        var send = () => CreateSender().SendAsync(CreateMessage(), cancellation.Token);

        await send.Should().ThrowAsync<OperationCanceledException>();
    }

    // The server has accepted the e-mail by then; reporting a failure would make a retry send it twice.
    [Fact]
    public async Task SendAsync_WhenQuittingFails_ShouldStillSucceed()
    {
        _client.DisconnectAsync(Arg.Any<bool>(), Arg.Any<CancellationToken>()).ThrowsAsync(new IOException("Connection reset."));

        var send = () => CreateSender().SendAsync(CreateMessage());

        await send.Should().NotThrowAsync();
        _sent.Should().NotBeNull();
    }

    [Fact]
    public async Task SendAsync_ShouldDisposeTheClient()
    {
        await CreateSender().SendAsync(CreateMessage());

        _client.Received(1).Dispose();
    }

    private SmtpEmailSender CreateSender(string? user = null, string? password = null) =>
        new(
            new StubSmtpClientFactory(_client),
            Options.Create(new SmtpOptions
            {
                Host = "smtp.sporeo.test",
                Port = 2525,
                Security = SecureSocketOptions.StartTls,
                User = user,
                Password = password,
                FromAddress = "no-reply@sporeo.app",
                Timeout = TimeSpan.FromSeconds(5)
            }),
            _logs.CreateLogger<SmtpEmailSender>());

    private static EmailMessage CreateMessage() => new(
        new EmailRecipient(UserId, Address),
        "PasswordReset",
        "Reset your password",
        "Plain text",
        "<p>Html</p>");

    private sealed class StubSmtpClientFactory(ISmtpClient client) : ISmtpClientFactory
    {
        public ISmtpClient Create() => client;
    }
}
