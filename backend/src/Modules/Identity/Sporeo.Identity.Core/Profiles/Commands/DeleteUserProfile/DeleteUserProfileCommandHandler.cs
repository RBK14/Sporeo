// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Microsoft.Extensions.Logging;
using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Identity.Core.Profiles.Abstractions;

namespace Sporeo.Identity.Core.Profiles.Commands.DeleteUserProfile;

// No validator: the identifier comes from the deletion event of an account. A database failure throws,
// so the caller can retry.
internal sealed class DeleteUserProfileCommandHandler(
    IUserProfileRepository profileRepository,
    ILogger<DeleteUserProfileCommandHandler> logger) : ICommandHandler<DeleteUserProfileCommand>
{
    public async Task<Result> Handle(DeleteUserProfileCommand request, CancellationToken cancellationToken)
    {
        var deleted = await profileRepository.DeleteAsync(request.UserId, cancellationToken);

        if (deleted)
        {
            logger.LogInformation("Deleted the profile of user {UserId}.", request.UserId);
        }
        else
        {
            logger.LogDebug("User {UserId} has no profile; the request was a duplicate or came first.", request.UserId);
        }

        return Result.Success();
    }
}
