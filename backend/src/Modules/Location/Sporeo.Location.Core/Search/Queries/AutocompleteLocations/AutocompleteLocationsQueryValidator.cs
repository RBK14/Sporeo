// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentValidation;
using Sporeo.BuildingBlocks.Application.Validation;
using Errors = Sporeo.Location.Core.Common.Errors;

namespace Sporeo.Location.Core.Search.Queries.AutocompleteLocations;

/// <summary>
/// Validates <see cref="AutocompleteLocationsQuery"/> search text, session token and language.
/// </summary>
internal sealed class AutocompleteLocationsQueryValidator : AbstractValidator<AutocompleteLocationsQuery>
{
    public AutocompleteLocationsQueryValidator()
    {
        RuleFor(query => query.Input)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithError(Errors.Search.InputRequired)
            .Must(input => input.Trim().Length <= Errors.Search.MaxInputLength)
            .WithError(Errors.Search.InputTooLong);

        SearchValidationRules.ApplySessionTokenRules(RuleFor(query => query.SessionToken));
        SearchValidationRules.ApplyLanguageCodeRules(RuleFor(query => query.LanguageCode));
    }
}
