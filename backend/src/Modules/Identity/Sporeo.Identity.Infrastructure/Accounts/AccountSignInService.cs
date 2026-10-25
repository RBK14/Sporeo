using Microsoft.AspNetCore.Identity;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Identity.Core.Common;
using Sporeo.Identity.Core.Sessions.Abstractions;
using Sporeo.Identity.Core.Sessions.Model;

namespace Sporeo.Identity.Infrastructure.Accounts;

/// <summary>
/// <see cref="IAccountSignInService"/> backed by ASP.NET Core Identity.
/// </summary>
/// <remarks>
/// Follows <c>SignInManager.CheckPasswordSignInAsync</c> on top of <see cref="UserManager{TUser}"/> alone.
/// SignInManager needs the HTTP context and the authentication schemes, which the <c>--migrate</c> and CLI hosts
/// do not have, and it would add nothing here: no cookie is ever issued.
/// </remarks>
internal sealed class AccountSignInService(UserManager<User> userManager, AccountPasswordVerifier passwordVerifier)
    : IAccountSignInService
{
    /// <inheritdoc />
    public async Task<Result<SignedInAccount>> CheckPasswordAsync(
        string email,
        string password,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            return Result.Failure<SignedInAccount>(Errors.SignIn.InvalidCredentials);
        }

        return await passwordVerifier.VerifyAsync(user, password) switch
        {
            PasswordVerification.Valid => await ToConfirmedAccountAsync(user),
            PasswordVerification.LockedOut => Result.Failure<SignedInAccount>(Errors.SignIn.LockedOut),
            _ => Result.Failure<SignedInAccount>(Errors.SignIn.InvalidCredentials)
        };
    }

    /// <inheritdoc />
    public async Task<Result<SignedInAccount>> GetActiveAccountAsync(
        Guid userId,
        string securityStamp,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // The lockout is not checked here on purpose. Anyone who knows the e-mail address can trigger it with a few
        // wrong passwords, so ending sessions on lockout would let them sign the owner out of every device.
        // It only stops new sign-ins; sessions end when the security stamp changes.
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null ||
            !string.Equals(await userManager.GetSecurityStampAsync(user), securityStamp, StringComparison.Ordinal))
        {
            return Result.Failure<SignedInAccount>(Errors.SignIn.SessionExpired);
        }

        // A session that began before confirmed addresses were required ends here, at its next refresh.
        return await ToConfirmedAccountAsync(user);
    }

    // On sign-in checked only after the right password, so a caller who does not know it cannot learn that the address
    // has an unconfirmed account; a wrong password is answered and counted the same way for every account. On refresh
    // the caller holds the session of the account already, so the answer tells them nothing new.
    private async Task<Result<SignedInAccount>> ToConfirmedAccountAsync(User user)
    {
        if (userManager.Options.SignIn.RequireConfirmedEmail && !await userManager.IsEmailConfirmedAsync(user))
        {
            return Result.Failure<SignedInAccount>(Errors.SignIn.EmailNotConfirmed);
        }

        return await ToSignedInAccountAsync(user);
    }

    private async Task<Result<SignedInAccount>> ToSignedInAccountAsync(User user)
    {
        var roles = await userManager.GetRolesAsync(user);
        var securityStamp = await userManager.GetSecurityStampAsync(user);

        return new SignedInAccount(user.Id, user.Email!, roles.ToArray(), securityStamp);
    }
}
