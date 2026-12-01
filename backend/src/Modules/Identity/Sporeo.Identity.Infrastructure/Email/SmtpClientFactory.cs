// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using MailKit.Net.Smtp;

namespace Sporeo.Identity.Infrastructure.Email;

/// <summary>
/// Creates a new SMTP client for each delivery, so tests can substitute the client.
/// </summary>
internal interface ISmtpClientFactory
{
    /// <summary>
    /// Creates a client that is not connected yet.
    /// </summary>
    /// <returns>A new client; the caller disposes it.</returns>
    ISmtpClient Create();
}

/// <summary>
/// Creates MailKit <see cref="SmtpClient"/> instances.
/// </summary>
internal sealed class SmtpClientFactory : ISmtpClientFactory
{
    /// <inheritdoc />
    public ISmtpClient Create() => new SmtpClient();
}
