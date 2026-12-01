// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Identity.Core.Sessions.Abstractions;
using Sporeo.Identity.Core.Sessions.Model;

namespace Sporeo.Identity.Core.Sessions.Commands.SignInWithPassword;

internal sealed class SignInWithPasswordCommandHandler(IAccountSignInService signInService)
    : ICommandHandler<SignInWithPasswordCommand, SignedInAccount>
{
    public async Task<Result<SignedInAccount>> Handle(
        SignInWithPasswordCommand request,
        CancellationToken cancellationToken)
    {
        var result = await signInService.CheckPasswordAsync(request.Email, request.Password, cancellationToken);

        return result.IsSuccess
            ? result.Value with { Roles = SignInClients.RolesFor(request.ClientId, result.Value.Roles) }
            : result;
    }
}
