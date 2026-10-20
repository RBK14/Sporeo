using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Identity.Core.Common;
using Sporeo.Identity.Core.Profiles.Abstractions;
using Sporeo.Identity.Core.Profiles.Model;

namespace Sporeo.Identity.Core.Profiles.Commands.UpdateUserProfile;

internal sealed class UpdateUserProfileCommandHandler(IUserProfileStore profileStore, TimeProvider timeProvider)
    : ICommandHandler<UpdateUserProfileCommand, UserProfile>
{
    public async Task<Result<UserProfile>> Handle(UpdateUserProfileCommand request, CancellationToken cancellationToken)
    {
        var profile = await profileStore.UpdateDisplayNameAsync(
            request.UserId,
            request.DisplayName.Trim(),
            timeProvider.GetUtcNow(),
            cancellationToken);

        return profile is null
            ? Result.Failure<UserProfile>(Errors.Profile.NotFound)
            : Result.Success(profile);
    }
}
