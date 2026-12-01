// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Api.Problems;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Identity.Core.Common;

namespace Sporeo.Identity.Api.Extensions;

internal static class ResultExtensions
{
    public static IResult ToProblemResult(this Error error)
    {
        if (error is ValidationError validationError)
        {
            return ProblemResults.ToValidationProblem(validationError);
        }

        // Each Identity error from Core.Common.Errors gets its own status code here as the use cases arrive.
        // An unmapped code is a programming error, so it surfaces as 500.
        var statusCode = error.Code switch
        {
            var code when code == Errors.Account.EmailTaken.Code => StatusCodes.Status409Conflict,
            var code when code == Errors.Account.InvalidResetToken.Code => StatusCodes.Status400BadRequest,
            var code when code == Errors.Account.InvalidConfirmationToken.Code => StatusCodes.Status400BadRequest,
            var code when code == Errors.Account.IncorrectPassword.Code => StatusCodes.Status400BadRequest,
            var code when code == Errors.Account.LastAdministrator.Code => StatusCodes.Status409Conflict,
            var code when code == Errors.SignIn.LockedOut.Code => StatusCodes.Status403Forbidden,
            var code when code == Errors.Profile.NotFound.Code => StatusCodes.Status404NotFound,
            _ => StatusCodes.Status500InternalServerError
        };

        return ProblemResults.ToProblem(error, statusCode);
    }
}
