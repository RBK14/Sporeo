// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Microsoft.Extensions.Logging;
using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Identity.Core.Profiles.Abstractions;
using Sporeo.Identity.Core.Profiles.Model;

namespace Sporeo.Identity.Core.Profiles.Commands.CreateUserProfile;

// No validator: the display name comes from an account that already exists, so it is normalized rather than rejected.
// A rejected name would leave the account without a profile. A database failure throws, so the caller can retry.
internal sealed class CreateUserProfileCommandHandler(
    IUserProfileRepository profileRepository,
    ILogger<CreateUserProfileCommandHandler> logger) : ICommandHandler<CreateUserProfileCommand>
{
    public async Task<Result> Handle(CreateUserProfileCommand request, CancellationToken cancellationToken)
    {
        var displayName = UserProfileDisplayName.Normalize(request.DisplayName, request.UserId);
        if (displayName != request.DisplayName?.Trim())
        {
            logger.LogWarning(
                "The display name of user {UserId} broke the profile rules and was replaced or shortened.",
                request.UserId);
        }

        var created = await profileRepository.TryCreateAsync(
            new UserProfile
            {
                UserId = request.UserId,
                DisplayName = displayName,
                CreatedAt = request.RegisteredAt,
                UpdatedAt = request.RegisteredAt
            },
            cancellationToken);

        if (created)
        {
            logger.LogInformation("Created the profile of user {UserId}.", request.UserId);
        }
        else
        {
            logger.LogDebug("The profile of user {UserId} already exists; the request was a duplicate.", request.UserId);
        }

        return Result.Success();
    }
}
