using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Identity.Core.Common;
using Sporeo.Identity.Core.EmailConfirmation.Abstractions;
using Sporeo.Identity.Core.EmailConfirmation.Model;
using Sporeo.Identity.Infrastructure.Persistence;

namespace Sporeo.Identity.Infrastructure.Accounts;

/// <summary>
/// <see cref="IEmailConfirmationService"/> backed by ASP.NET Core Identity. The tokens come from
/// <see cref="EmailConfirmationTokenProvider"/>: they are encrypted with the Data Protection keys of the database and
/// carry the security stamp, so a password reset or the end of all sessions spends the links sent before.
/// </summary>
internal sealed partial class EmailConfirmationService(
    UserManager<User> userManager,
    IdentityDbContext dbContext,
    IOptions<EmailConfirmationTokenProviderOptions> tokenOptions,
    ILogger<EmailConfirmationService> logger) : IEmailConfirmationService
{
    /// <inheritdoc />
    public async Task<EmailConfirmationTicket?> CreateTokenAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return await CreateTicketAsync(await userManager.FindByIdAsync(userId.ToString()));
    }

    /// <inheritdoc />
    public async Task<EmailConfirmationTicket?> CreateTokenAsync(string email, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return await CreateTicketAsync(await userManager.FindByEmailAsync(email));
    }

    /// <inheritdoc />
    public async Task<Result> ConfirmAsync(Guid userId, string token, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null || !TryDecode(token, out var decodedToken))
        {
            return Result.Failure(Errors.Account.InvalidConfirmationToken);
        }

        // A wrong sign-in running at the same time collides on the concurrency stamp. It does not change the security
        // stamp, so the token stays valid and the confirmation is retried on fresh data.
        var confirmation = await IdentityConcurrency.TryWriteAsync(
            dbContext,
            user,
            () => userManager.ConfirmEmailAsync(user, decodedToken),
            "Confirming the e-mail address");

        if (!confirmation.Succeeded)
        {
            // Checked before the translator, which treats every code it does not know as a bug.
            if (confirmation.Errors.Any(error => error.Code == nameof(IdentityErrorDescriber.InvalidToken)))
            {
                return Result.Failure(Errors.Account.InvalidConfirmationToken);
            }

            return Result.Failure(IdentityErrorTranslator.Translate(confirmation));
        }

        LogEmailConfirmed(user.Id);

        return Result.Success();
    }

    private async Task<EmailConfirmationTicket?> CreateTicketAsync(User? user)
    {
        if (user is null || await userManager.IsEmailConfirmedAsync(user))
        {
            return null;
        }

        var token = await userManager.GenerateEmailConfirmationTokenAsync(user);

        // The token is base64 with '+', '/' and '='; base64url keeps the link intact in every mail client.
        return new EmailConfirmationTicket(
            user.Id,
            user.Email!,
            WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token)),
            tokenOptions.Value.TokenLifespan);
    }

    private static bool TryDecode(string token, out string decoded)
    {
        try
        {
            decoded = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(token));
            return true;
        }
        catch (FormatException)
        {
            decoded = string.Empty;
            return false;
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Confirmed the e-mail address of user {UserId}.")]
    private partial void LogEmailConfirmed(Guid userId);
}
