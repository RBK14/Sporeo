// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using Sporeo.Identity.Core.Email.Abstractions;
using Sporeo.Identity.Core.Email.Model;

namespace Sporeo.Identity.Api.Tests.Infrastructure;

/// <summary>
/// Keeps the sent e-mails in memory instead of reaching an SMTP server, so tests read the links they carry.
/// </summary>
public sealed partial class FakeEmailSender : IEmailSender
{
    private readonly ConcurrentQueue<EmailMessage> _sent = new();

    /// <summary>
    /// Gets the e-mails sent so far, oldest first.
    /// </summary>
    public IReadOnlyList<EmailMessage> Sent => _sent.ToArray();

    /// <summary>
    /// Gets the e-mails sent so far to the account.
    /// </summary>
    public IReadOnlyList<EmailMessage> SentTo(Guid userId) => _sent.Where(message => message.To.UserId == userId).ToArray();

    /// <summary>
    /// Reads the <c>userId</c> and <c>token</c> query parameters of the frontend link in the latest e-mail of the kind
    /// sent to the account, the way the frontend page reads them.
    /// </summary>
    public (Guid UserId, string Token) ReadLink(Guid userId, string kind)
    {
        var message = SentTo(userId).Last(sent => sent.Kind == kind);
        var link = LinkPattern().Match(message.TextBody);
        if (!link.Success)
        {
            throw new InvalidOperationException($"The {kind} e-mail carries no link with userId and token.");
        }

        return (Guid.Parse(link.Groups["userId"].Value), Uri.UnescapeDataString(link.Groups["token"].Value));
    }

    /// <inheritdoc />
    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _sent.Enqueue(message);

        return Task.CompletedTask;
    }

    [GeneratedRegex(@"\?userId=(?<userId>[0-9a-fA-F-]{36})&token=(?<token>[^\s&]+)")]
    private static partial Regex LinkPattern();
}
