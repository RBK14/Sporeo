using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.Identity.Core.Profiles.Model;

namespace Sporeo.Identity.Core.Profiles.Queries.GetUserProfile;

/// <summary>
/// Query that reads the profile of an account.
/// </summary>
/// <param name="UserId">The account whose profile is read.</param>
public sealed record GetUserProfileQuery(Guid UserId) : IQuery<UserProfile>;
