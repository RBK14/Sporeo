// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentValidation;

namespace Sporeo.Location.Core.Search.Queries.GetLocationDetails;

/// <summary>
/// Validates <see cref="GetLocationDetailsQuery"/> place id, session token and language.
/// </summary>
internal sealed class GetLocationDetailsQueryValidator : AbstractValidator<GetLocationDetailsQuery>
{
    public GetLocationDetailsQueryValidator()
    {
        SearchValidationRules.ApplyPlaceIdRules(RuleFor(query => query.PlaceId));
        SearchValidationRules.ApplySessionTokenRules(RuleFor(query => query.SessionToken));
        SearchValidationRules.ApplyLanguageCodeRules(RuleFor(query => query.LanguageCode));
    }
}
