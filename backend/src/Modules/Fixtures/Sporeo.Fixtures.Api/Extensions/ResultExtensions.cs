using System.Text.Json;
using Sporeo.BuildingBlocks.Domain.Results;
using AppErrors = Sporeo.Fixtures.Application.Common.Errors;
using DomainErrors = Sporeo.Fixtures.Domain.Common.Errors;

namespace Sporeo.Fixtures.Api.Extensions;

internal static class ResultExtensions
{
    // A busy catalog lock is usually released within a few seconds.
    private const string BusyRetryAfterSeconds = "5";

    public static IResult ToProblemResult(this Error error)
    {
        if (error is ValidationError validationError)
        {
            var errors = validationError.Errors
                .GroupBy(e => string.IsNullOrWhiteSpace(e.PropertyName) ? e.Code : ToCamelCasePath(e.PropertyName!))
                .ToDictionary(
                    g => g.Key,
                    g => g.Select(e => e.Message).ToArray());

            return Results.ValidationProblem(
                errors,
                extensions: new Dictionary<string, object?>
                {
                    ["codes"] = validationError.Errors
                        .Select(e => e.Code)
                        .Distinct()
                        .ToArray()
                });
        }

        var statusCode = error.Code switch
        {
            var code when code is
                DomainErrors.Fixture.NotFoundCode or
                DomainErrors.Venue.NotFoundCode or
                DomainErrors.Sport.NotFoundCode or
                DomainErrors.League.NotFoundCode or
                DomainErrors.Season.NotFoundCode
                => StatusCodes.Status404NotFound,

            var code when code == AppErrors.Catalog.InvalidRequest.Code
                || code == AppErrors.Catalog.IdentityMismatch.Code
                || code == AppErrors.Catalog.ItemNotFoundInCache.Code
                || code == AppErrors.League.InvalidSportId.Code
                || code == AppErrors.Fixture.SportIdRequired.Code
                || code == AppErrors.Fixture.LeagueIdRequiredForSeason.Code
                || code == AppErrors.Fixture.StartDateRequired.Code
                || code == AppErrors.Fixture.InvalidStatus.Code
                || code == DomainErrors.Sport.EmptyName.Code
                || code == DomainErrors.League.EmptyName.Code
                || code == DomainErrors.Season.EmptyName.Code
                || code == DomainErrors.Venue.EmptyName.Code
                || code == DomainErrors.Fixture.EmptyName.Code
                || code == DomainErrors.League.InconsistentHierarchy.Code
                || code == DomainErrors.Season.InconsistentHierarchy.Code
                || code == DomainErrors.ExternalProvider.InvalidKey.Code
                || code == DomainErrors.ExternalProvider.EmptyProviderId.Code
                || code == DomainErrors.ExternalProvider.ProviderIdTooLong.Code
                || code == AppErrors.Catalog.UnknownProvider.Code
                || code == AppErrors.AdminFilters.UnknownProvider.Code
                || code == DomainErrors.Venue.Coordinates.InvalidLatitude.Code
                || code == DomainErrors.Venue.Coordinates.InvalidLongitude.Code
                || code == DomainErrors.Venue.Address.EmptyStreet.Code
                || code == DomainErrors.Venue.Address.EmptyCity.Code
                || code == DomainErrors.Venue.Address.EmptyCountry.Code
                || code == AppErrors.AdminCommands.PayloadRequired.Code
                || code == AppErrors.AdminCommands.FieldRequired.Code
                || code == AppErrors.AdminCommands.ValueTooLongCode
                || code == AppErrors.Venue.GeocodingRetryEmpty.Code
                || code == AppErrors.Venue.GeocodingRetryTooMany.Code
                || code == AppErrors.AdminDashboard.RecentFixturesLimitOutOfRange.Code
                => StatusCodes.Status400BadRequest,

            var code when code == AppErrors.Catalog.CacheExpired.Code
                || code == DomainErrors.Fixture.Deleted.Code
                || code == DomainErrors.Venue.Deleted.Code
                || code == DomainErrors.Sport.Deleted.Code
                || code == DomainErrors.League.Deleted.Code
                || code == DomainErrors.Season.Deleted.Code
                || code == DomainErrors.Fixture.LockedForSync.Code
                || code == DomainErrors.Venue.LockedForSync.Code
                || code == DomainErrors.League.LockedForSync.Code
                || code == DomainErrors.Season.LockedForSync.Code
                || code == DomainErrors.Fixture.Finished.Code
                || code == DomainErrors.Fixture.InvalidStatusTransition.Code
                || code == DomainErrors.Fixture.CancelledCannotBeUnlocked.Code
                || code == DomainErrors.Fixture.NotLinkedToProvider.Code
                || code == DomainErrors.Venue.NotLinkedToProvider.Code
                || code == DomainErrors.League.NotLinkedToProvider.Code
                => StatusCodes.Status409Conflict,

            var code when code == AppErrors.ExternalProvider.Transient.Code
                || code == AppErrors.ExternalProvider.RateLimited.Code
                || code == AppErrors.ExternalProvider.Unavailable.Code
                || code == AppErrors.Locking.ResourceBusy.Code
                => StatusCodes.Status503ServiceUnavailable,

            var code when code == AppErrors.ExternalProvider.Unauthorized.Code
                || code == AppErrors.ExternalProvider.Permanent.Code
                || code == AppErrors.ExternalProvider.InvalidPayload.Code
                => StatusCodes.Status502BadGateway,

            _ => StatusCodes.Status500InternalServerError
        };

        var problem = Results.Problem(
            detail: error.Message,
            statusCode: statusCode,
            extensions: new Dictionary<string, object?>
            {
                ["code"] = error.Code
            });

        return error.Code == AppErrors.Locking.ResourceBusy.Code
            ? new HeaderResult(problem, "Retry-After", BusyRetryAfterSeconds)
            : problem;
    }

    // Dictionary keys bypass the JSON naming policy, so property paths are camel-cased here
    // to match the response body (e.g. "Pagination.PageSize" -> "pagination.pageSize").
    private static string ToCamelCasePath(string propertyName) =>
        string.Join('.', propertyName.Split('.').Select(JsonNamingPolicy.CamelCase.ConvertName));
}
