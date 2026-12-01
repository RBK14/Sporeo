// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Net.Sockets;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;
using Sporeo.Identity.Core.Email;
using Sporeo.Identity.Core.Email.Abstractions;
using Sporeo.Identity.Core.Email.Model;
using Sporeo.Identity.Infrastructure.Configuration;

namespace Sporeo.Identity.Infrastructure.Email;

/// <summary>
/// <see cref="IEmailSender"/> over SMTP with MailKit. Each delivery opens its own connection: the Identity service
/// sends few e-mails, so a pool of connections is not worth its upkeep.
/// </summary>
/// <remarks>
/// Logs name the kind of e-mail and the recipient's user id only. The client gets no protocol logger, which would
/// record the addresses and the content, and a failure that may carry the address is not kept as the inner exception.
/// </remarks>
internal sealed partial class SmtpEmailSender(
    ISmtpClientFactory clientFactory,
    IOptions<SmtpOptions> options,
    ILogger<SmtpEmailSender> logger) : IEmailSender
{
    /// <inheritdoc />
    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);

        // Host, FromAddress and, with a user, Password are guaranteed by the validated options.
        var smtp = options.Value;
        using var client = clientFactory.Create();

        try
        {
            var mimeMessage = CreateMimeMessage(message, smtp);

            client.Timeout = (int)smtp.Timeout.TotalMilliseconds;
            await client.ConnectAsync(smtp.Host!, smtp.Port, smtp.Security, cancellationToken);

            if (!string.IsNullOrWhiteSpace(smtp.User))
            {
                await client.AuthenticateAsync(smtp.User, smtp.Password!, cancellationToken);
            }

            await client.SendAsync(mimeMessage, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            var innerException = CarriesNoAddress(exception) ? exception : null;
            LogDeliveryFailed(message.Kind, message.To.UserId, exception.GetType().Name, innerException);

            throw new EmailDeliveryException(message.Kind, message.To.UserId, innerException);
        }
        finally
        {
            await QuitAsync(client);
        }

        LogSent(message.Kind, message.To.UserId);
    }

    private static MimeMessage CreateMimeMessage(EmailMessage message, SmtpOptions smtp)
    {
        var body = new BodyBuilder
        {
            TextBody = message.TextBody,
            HtmlBody = message.HtmlBody
        };

        var mimeMessage = new MimeMessage
        {
            Subject = message.Subject,
            Body = body.ToMessageBody()
        };
        mimeMessage.From.Add(new MailboxAddress(smtp.FromName, smtp.FromAddress!));
        mimeMessage.To.Add(new MailboxAddress(string.Empty, message.To.Address));

        return mimeMessage;
    }

    // Connection failures say nothing about the recipient and help to diagnose the server. A rejected command, such as
    // RCPT TO, and an address that does not parse may quote the address.
    private static bool CarriesNoAddress(Exception exception) =>
        exception is IOException
            or SocketException
            or TimeoutException
            or SslHandshakeException
            or AuthenticationException
            or SmtpProtocolException
            or ServiceNotConnectedException;

    // The e-mail is accepted once SendAsync completes, so a failure to say goodbye must not report it as undelivered:
    // a retry would send it twice.
    private async Task QuitAsync(ISmtpClient client)
    {
        if (!client.IsConnected)
        {
            return;
        }

        try
        {
            await client.DisconnectAsync(quit: true, CancellationToken.None);
        }
        catch (Exception exception)
        {
            LogDisconnectFailed(exception.GetType().Name);
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Sent the {EmailKind} e-mail to user {UserId}.")]
    private partial void LogSent(string emailKind, Guid userId);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Failed to send the {EmailKind} e-mail to user {UserId}: {FailureType}.")]
    private partial void LogDeliveryFailed(string emailKind, Guid userId, string failureType, Exception? exception);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Closing the SMTP connection failed: {FailureType}.")]
    private partial void LogDisconnectFailed(string failureType);
}
