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
internal sealed class AccountSignInService(UserManager<User> userManager) : IAccountSignInService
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

        if (userManager.Options.SignIn.RequireConfirmedEmail && !await userManager.IsEmailConfirmedAsync(user))
        {
            return Result.Failure<SignedInAccount>(Errors.SignIn.NotAllowed);
        }

        // A locked-out account is rejected before the password check, so guessing goes on failing during the lockout.
        if (await userManager.IsLockedOutAsync(user))
        {
            return Result.Failure<SignedInAccount>(Errors.SignIn.LockedOut);
        }

        if (await userManager.CheckPasswordAsync(user, password))
        {
            if (await userManager.GetAccessFailedCountAsync(user) > 0)
            {
                await userManager.ResetAccessFailedCountAsync(user);
            }

            return await ToSignedInAccountAsync(user);
        }

        await userManager.AccessFailedAsync(user);

        return Result.Failure<SignedInAccount>(
            await userManager.IsLockedOutAsync(user) ? Errors.SignIn.LockedOut : Errors.SignIn.InvalidCredentials);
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

        return await ToSignedInAccountAsync(user);
    }

    private async Task<Result<SignedInAccount>> ToSignedInAccountAsync(User user)
    {
        var roles = await userManager.GetRolesAsync(user);
        var securityStamp = await userManager.GetSecurityStampAsync(user);

        return new SignedInAccount(user.Id, user.Email!, roles.ToArray(), securityStamp);
    }
}
