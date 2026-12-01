// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.ComponentModel.DataAnnotations;
using MailKit.Security;

namespace Sporeo.Identity.Infrastructure.Configuration;

/// <summary>
/// The SMTP server that sends the e-mails of the Identity service. Locally the AppHost points it at MailPit.
/// </summary>
public sealed class SmtpOptions
{
    /// <summary>
    /// Configuration section name.
    /// </summary>
    public const string SectionName = "Email:Smtp";

    /// <summary>
    /// Gets the host name of the SMTP server.
    /// </summary>
    [Required]
    public string? Host { get; init; }

    /// <summary>
    /// Gets the port of the SMTP server; 587 is the submission port with STARTTLS.
    /// </summary>
    [Range(1, 65535)]
    public int Port { get; init; } = 587;

    /// <summary>
    /// Gets how the connection is secured: <c>StartTls</c> on the submission port, <c>SslOnConnect</c> on port 465.
    /// <c>None</c> is allowed only in Development, for MailPit.
    /// </summary>
    public SecureSocketOptions Security { get; init; } = SecureSocketOptions.StartTls;

    /// <summary>
    /// Gets the user name to authenticate with; without it the client does not authenticate.
    /// </summary>
    public string? User { get; init; }

    /// <summary>
    /// Gets the password of <see cref="User"/>. A secret: pass it from user secrets or the environment.
    /// </summary>
    public string? Password { get; init; }

    /// <summary>
    /// Gets the sender address of every e-mail.
    /// </summary>
    [Required]
    [EmailAddress]
    public string? FromAddress { get; init; } = "no-reply@sporeo.app";

    /// <summary>
    /// Gets the sender name shown next to <see cref="FromAddress"/>.
    /// </summary>
    [Required]
    public string FromName { get; init; } = "Sporeo";

    /// <summary>
    /// Gets how long each step of a delivery may take. Kept short, because some e-mails are sent while a request waits.
    /// </summary>
    [Range(typeof(TimeSpan), "00:00:01", "00:02:00")]
    public TimeSpan Timeout { get; init; } = TimeSpan.FromSeconds(10);
}
