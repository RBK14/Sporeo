// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Sporeo.Identity.Infrastructure.Accounts;

/// <summary>
/// The token provider of the e-mail confirmation links. The default <see cref="DataProtectorTokenProvider{TUser}"/>
/// has one lifespan, which suits password resets; this one has its own, so a confirmation link can stay valid longer.
/// </summary>
internal sealed class EmailConfirmationTokenProvider(
    IDataProtectionProvider dataProtectionProvider,
    IOptions<EmailConfirmationTokenProviderOptions> options,
    ILogger<DataProtectorTokenProvider<User>> logger)
    : DataProtectorTokenProvider<User>(dataProtectionProvider, options, logger)
{
    /// <summary>
    /// The name the provider is registered under in <see cref="TokenOptions"/>.
    /// </summary>
    public const string ProviderName = "EmailConfirmation";
}

/// <summary>
/// Options of <see cref="EmailConfirmationTokenProvider"/>. The name sets the Data Protection purpose apart from the
/// default provider, so a password reset token never passes as a confirmation token or the other way round.
/// </summary>
internal sealed class EmailConfirmationTokenProviderOptions : DataProtectionTokenProviderOptions
{
    public EmailConfirmationTokenProviderOptions()
    {
        Name = "EmailConfirmationDataProtectorTokenProvider";
    }
}
