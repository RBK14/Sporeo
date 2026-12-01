// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Identity.Core.Sessions.Abstractions;

namespace Sporeo.Identity.Core.Sessions.Commands.RevokeAllSessions;

internal sealed class RevokeAllSessionsCommandHandler(ISessionRevoker sessionRevoker)
    : ICommandHandler<RevokeAllSessionsCommand>
{
    public async Task<Result> Handle(RevokeAllSessionsCommand request, CancellationToken cancellationToken)
    {
        await sessionRevoker.RevokeAllAsync(request.UserId, cancellationToken);

        return Result.Success();
    }
}
