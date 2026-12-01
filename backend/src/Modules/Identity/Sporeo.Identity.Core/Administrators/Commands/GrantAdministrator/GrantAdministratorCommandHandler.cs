// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Identity.Core.Accounts.Abstractions;
using Sporeo.Identity.Core.Administrators.Abstractions;
using Sporeo.Identity.Core.Administrators.Model;
using Sporeo.Identity.Core.Common;

namespace Sporeo.Identity.Core.Administrators.Commands.GrantAdministrator;

// The password and the sessions stay as they are: the refresh grant reads the roles again, so the role reaches the
// tokens of the web client on its next refresh.
// TODO: Administrators should need a stronger password than ordinary accounts. Once a password validator enforces that
// for the Admin role (see AddAccounts), granting the role must also force a new password: remove the current one
// (RemovePasswordAsync), end the sessions (ISessionRevoker) and e-mail the link that sets a new one, as
// CreateAdministrator does. The old password cannot be checked against the new rules from its hash.
internal sealed class GrantAdministratorCommandHandler(
    IAccountService accountService,
    IAdministratorRoleService administratorRoleService) : ICommandHandler<GrantAdministratorCommand, AdministratorChange>
{
    public async Task<Result<AdministratorChange>> Handle(
        GrantAdministratorCommand request,
        CancellationToken cancellationToken)
    {
        var account = await accountService.FindByEmailAsync(request.Email.Trim(), cancellationToken);
        if (account is null)
        {
            return Result.Failure<AdministratorChange>(Errors.Account.NotFound);
        }

        var granted = await administratorRoleService.GrantAsync(account.Id, cancellationToken);

        return granted.IsFailure
            ? Result.Failure<AdministratorChange>(granted.Error)
            : new AdministratorChange(account.Id, granted.Value);
    }
}
