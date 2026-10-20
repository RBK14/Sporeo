using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Identity.Core.Accounts.Model;

namespace Sporeo.Identity.Core.Accounts.Abstractions;

/// <summary>
/// Operations on accounts. The implementation hides the account store, so Core does not depend on ASP.NET Core Identity.
/// </summary>
/// <remarks>
/// This port sits under the use cases: MediatR handlers in Core call it, and only its implementation
/// touches <c>UserManager</c>. It is not a replacement for commands and queries.
/// </remarks>
// TODO: Split this port before it turns into a catch-all for every account operation. Once it grows past
// a handful of methods, move each group behind its own small interface, e.g. IAccountStore (find, create,
// delete), IPasswordService (check, reset tokens, reset) and IRoleService (grant, revoke, last admin check).
// Each handler then depends only on what it uses, and tests mock less.
public interface IAccountService
{
    /// <summary>
    /// Finds an account by its e-mail address.
    /// </summary>
    /// <param name="email">The e-mail address to look for.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The account, or <see langword="null"/> when no account uses the address.</returns>
    Task<AccountSummary?> FindByEmailAsync(string email, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates an account together with its roles and records <c>UserRegisteredIntegrationEvent</c> for delivery.
    /// Either all three are saved or nothing is.
    /// </summary>
    /// <param name="account">The account to create.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>
    /// The identifier of the new account, <see cref="Common.Errors.Account.EmailTaken"/> when the address is in use,
    /// or a <see cref="ValidationError"/> when the e-mail or password breaks the account rules.
    /// </returns>
    Task<Result<Guid>> CreateAsync(NewAccount account, CancellationToken cancellationToken = default);
}
