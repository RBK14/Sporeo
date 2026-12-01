// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Text.RegularExpressions;
using FluentValidation;
using Sporeo.BuildingBlocks.Application.Validation;
using Errors = Sporeo.Location.Core.Common.Errors;

namespace Sporeo.Location.Core.Search;

/// <summary>
/// Validation rules shared by the location search queries.
/// </summary>
internal static partial class SearchValidationRules
{
    /// <summary>
    /// Applies the session token rules: required, at most <see cref="Errors.Search.MaxSessionTokenLength"/> characters
    /// of the URL and filename safe base64 alphabet, as the provider requires.
    /// </summary>
    public static void ApplySessionTokenRules<T>(IRuleBuilderInitial<T, string> rule) =>
        rule.Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithError(Errors.Search.SessionTokenRequired)
            .Must((string token) => IsUrlSafeToken(token, Errors.Search.MaxSessionTokenLength))
            .WithError(Errors.Search.InvalidSessionToken);

    /// <summary>
    /// Applies the place id rules: required, at most <see cref="Errors.Search.MaxPlaceIdLength"/> characters
    /// of the URL and filename safe base64 alphabet, so it cannot change the provider request path.
    /// </summary>
    public static void ApplyPlaceIdRules<T>(IRuleBuilderInitial<T, string> rule) =>
        rule.Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithError(Errors.Search.PlaceIdRequired)
            .Must((string placeId) => IsUrlSafeToken(placeId, Errors.Search.MaxPlaceIdLength))
            .WithError(Errors.Search.InvalidPlaceId);

    /// <summary>
    /// Applies the optional language code rule: a language tag such as <c>pl</c> or <c>en-GB</c>.
    /// </summary>
    public static void ApplyLanguageCodeRules<T>(IRuleBuilder<T, string?> rule) =>
        rule.Matches(LanguageCodeRegex())
            .WithError(Errors.Search.InvalidLanguageCode);

    private static bool IsUrlSafeToken(string value, int maxLength) =>
        value.Length <= maxLength && UrlSafeTokenRegex().IsMatch(value);

    // \z rather than $, which would also accept a trailing newline.
    [GeneratedRegex(@"^[A-Za-z0-9_-]+\z", RegexOptions.CultureInvariant)]
    private static partial Regex UrlSafeTokenRegex();

    [GeneratedRegex(@"^[A-Za-z]{2,3}(-[A-Za-z0-9]{2,8})?\z", RegexOptions.CultureInvariant)]
    private static partial Regex LanguageCodeRegex();
}
