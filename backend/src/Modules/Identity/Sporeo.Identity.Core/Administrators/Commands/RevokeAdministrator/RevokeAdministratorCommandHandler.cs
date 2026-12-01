// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Identity.Core.Accounts.Abstractions;
using Sporeo.Identity.Core.Administrators.Abstractions;
using Sporeo.Identity.Core.Administrators.Model;
using Sporeo.Identity.Core.Common;
using Sporeo.Identity.Core.Sessions.Abstractions;

namespace Sporeo.Identity.Core.Administrators.Commands.RevokeAdministrator;

internal sealed class RevokeAdministratorCommandHandler(
    IAccountService accountService,
    IAdministratorRoleService administratorRoleService,
    ISessionRevoker sessionRevoker) : ICommandHandler<RevokeAdministratorCommand, AdministratorChange>
{
    public async Task<Result<AdministratorChange>> Handle(
        RevokeAdministratorCommand request,
        CancellationToken cancellationToken)
    {
        var account = await accountService.FindByEmailAsync(request.Email.Trim(), cancellationToken);
        if (account is null)
        {
            return Result.Failure<AdministratorChange>(Errors.Account.NotFound);
        }

        var revoked = await administratorRoleService.RevokeAsync(account.Id, cancellationToken);
        if (revoked.IsFailure)
        {
            return Result.Failure<AdministratorChange>(revoked.Error);
        }

        // Losing the role does not change the security stamp, so the refresh tokens issued with the Admin role would
        // keep working. Ending the sessions changes it; the access tokens expire within their short lifetime.
        if (revoked.Value)
        {
            await sessionRevoker.RevokeAllAsync(account.Id, cancellationToken);
        }

        return new AdministratorChange(account.Id, revoked.Value);
    }
}
