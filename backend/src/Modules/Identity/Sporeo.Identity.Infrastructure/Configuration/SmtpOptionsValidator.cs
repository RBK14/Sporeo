// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using MailKit.Security;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Sporeo.Identity.Infrastructure.Configuration;

/// <summary>
/// Rejects an unsecured SMTP connection outside Development and credentials given only in part.
/// </summary>
internal sealed class SmtpOptionsValidator(IHostEnvironment environment) : IValidateOptions<SmtpOptions>
{
    /// <inheritdoc />
    public ValidateOptionsResult Validate(string? name, SmtpOptions options)
    {
        var failures = new List<string>();

        if (options.Security == SecureSocketOptions.None && !environment.IsDevelopment())
        {
            failures.Add(
                $"{SmtpOptions.SectionName}:Security None is allowed only in Development; " +
                "the e-mails carry password reset links.");
        }

        if (string.IsNullOrWhiteSpace(options.User) != string.IsNullOrWhiteSpace(options.Password))
        {
            failures.Add($"{SmtpOptions.SectionName}:User and Password must be set together.");
        }

        return failures.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(failures);
    }
}
