using Sporeo.BuildingBlocks.Api.Problems;
using Sporeo.BuildingBlocks.Domain.Results;
using Errors = Sporeo.Location.Core.Common.Errors;

namespace Sporeo.Location.Api.Extensions;

internal static class ResultExtensions
{
    public static IResult ToProblemResult(this Error error)
    {
        if (error is ValidationError validationError)
        {
            return ProblemResults.ToValidationProblem(validationError);
        }

        var statusCode = error.Code switch
        {
            var code when code == Errors.Search.PlaceNotFound.Code
                => StatusCodes.Status404NotFound,

            var code when code == Errors.Search.InputRequired.Code
                || code == Errors.Search.InputTooLong.Code
                || code == Errors.Search.SessionTokenRequired.Code
                || code == Errors.Search.InvalidSessionToken.Code
                || code == Errors.Search.PlaceIdRequired.Code
                || code == Errors.Search.InvalidPlaceId.Code
                || code == Errors.Search.InvalidLanguageCode.Code
                || code == Errors.Search.InvalidRequest.Code
                => StatusCodes.Status400BadRequest,

            var code when code == Errors.Search.RateLimited.Code
                || code == Errors.Search.ProviderUnavailable.Code
                => StatusCodes.Status503ServiceUnavailable,

            var code when code == Errors.Search.ProviderRejected.Code
                || code == Errors.Search.ParseError.Code
                => StatusCodes.Status502BadGateway,

            _ => StatusCodes.Status500InternalServerError
        };

        return ProblemResults.ToProblem(error, statusCode);
    }
}
