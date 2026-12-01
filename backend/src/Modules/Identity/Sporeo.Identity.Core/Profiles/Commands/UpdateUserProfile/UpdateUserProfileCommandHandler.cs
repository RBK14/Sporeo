// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Identity.Core.Common;
using Sporeo.Identity.Core.Profiles.Abstractions;
using Sporeo.Identity.Core.Profiles.Model;

namespace Sporeo.Identity.Core.Profiles.Commands.UpdateUserProfile;

internal sealed class UpdateUserProfileCommandHandler(IUserProfileRepository profileRepository, TimeProvider timeProvider)
    : ICommandHandler<UpdateUserProfileCommand, UserProfile>
{
    public async Task<Result<UserProfile>> Handle(UpdateUserProfileCommand request, CancellationToken cancellationToken)
    {
        var profile = await profileRepository.UpdateDisplayNameAsync(
            request.UserId,
            request.DisplayName.Trim(),
            timeProvider.GetUtcNow(),
            cancellationToken);

        return profile is null
            ? Result.Failure<UserProfile>(Errors.Profile.NotFound)
            : Result.Success(profile);
    }
}
