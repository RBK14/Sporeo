using System.Collections.Concurrent;
using Sporeo.Identity.Core.Email.Abstractions;
using Sporeo.Identity.Core.Email.Model;

namespace Sporeo.Identity.Api.Tests.Infrastructure;

/// <summary>
/// Keeps the sent e-mails in memory instead of reaching an SMTP server, so tests read the links they carry.
/// </summary>
public sealed class FakeEmailSender : IEmailSender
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

    /// <inheritdoc />
    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _sent.Enqueue(message);

        return Task.CompletedTask;
    }
}
