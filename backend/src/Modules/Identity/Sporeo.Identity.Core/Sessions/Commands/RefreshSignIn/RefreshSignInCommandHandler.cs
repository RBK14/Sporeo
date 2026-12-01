// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Identity.Core.Sessions.Abstractions;
using Sporeo.Identity.Core.Sessions.Model;

namespace Sporeo.Identity.Core.Sessions.Commands.RefreshSignIn;

internal sealed class RefreshSignInCommandHandler(IAccountSignInService signInService)
    : ICommandHandler<RefreshSignInCommand, SignedInAccount>
{
    public async Task<Result<SignedInAccount>> Handle(
        RefreshSignInCommand request,
        CancellationToken cancellationToken)
    {
        // The roles are read again, so a role granted or revoked since the last refresh reaches the new tokens.
        var result = await signInService.GetActiveAccountAsync(request.UserId, request.SecurityStamp, cancellationToken);

        return result.IsSuccess
            ? result.Value with { Roles = SignInClients.RolesFor(request.ClientId, result.Value.Roles) }
            : result;
    }
}
