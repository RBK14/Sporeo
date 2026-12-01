// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using MediatR;
using Sporeo.BuildingBlocks.Api.Endpoints;
using Sporeo.BuildingBlocks.Api.Problems;
using Sporeo.BuildingBlocks.Application.Abstractions.Identity;
using Sporeo.Identity.Api.Extensions;
using Sporeo.Identity.Contracts.Profiles;
using Sporeo.Identity.Core.Profiles.Commands.UpdateUserProfile;
using Sporeo.Identity.Core.Profiles.Model;
using Sporeo.Identity.Core.Profiles.Queries.GetUserProfile;

namespace Sporeo.Identity.Api.Endpoints.Profiles;

/// <summary>
/// The profile of the signed-in user. It knows the user only through <see cref="IUserContext"/>, not the scheme that
/// authenticated the request, so it keeps working when the profiles move to a service that validates with JwtBearer.
/// </summary>
public sealed class ProfileEndpoints : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("api/v1/me/profile")
            .WithTags("Profiles")
            .RequireAuthorization();

        group.MapGet(string.Empty, GetAsync)
            .WithName("GetUserProfile")
            .WithSummary("Returns the profile of the signed-in user.")
            .WithDescription(
                "The profile is created from the registration event moments after sign-up; until then the answer is 404.")
            .Produces<UserProfileResponse>()
            .ProducesApiProblem(StatusCodes.Status404NotFound)
            .ProducesApiProblem(StatusCodes.Status500InternalServerError);

        group.MapPut(string.Empty, UpdateAsync)
            .WithName("UpdateUserProfile")
            .WithSummary("Changes the profile of the signed-in user.")
            .WithDescription("Sets the display name, trimmed and 2 to 50 characters long, and returns the changed profile.")
            .Produces<UserProfileResponse>()
            .ProducesApiValidationProblem()
            .ProducesApiProblem(StatusCodes.Status404NotFound)
            .ProducesApiProblem(StatusCodes.Status500InternalServerError);
    }

    private static async Task<IResult> GetAsync(
        IUserContext userContext,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetUserProfileQuery(userContext.UserId), cancellationToken);

        return result.IsSuccess ? Results.Ok(ToResponse(result.Value)) : result.Error.ToProblemResult();
    }

    private static async Task<IResult> UpdateAsync(
        UpdateUserProfileRequest request,
        IUserContext userContext,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new UpdateUserProfileCommand(userContext.UserId, request.DisplayName),
            cancellationToken);

        return result.IsSuccess ? Results.Ok(ToResponse(result.Value)) : result.Error.ToProblemResult();
    }

    private static UserProfileResponse ToResponse(UserProfile profile) =>
        new(profile.UserId, profile.DisplayName, profile.CreatedAt, profile.UpdatedAt);
}
