// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentValidation;
using Sporeo.BuildingBlocks.Domain.Results;

namespace Sporeo.BuildingBlocks.Application.Validation;

/// <summary>
/// Ties FluentValidation rules to the <see cref="Error"/> definitions of a module.
/// </summary>
public static class RuleBuilderErrorExtensions
{
    /// <summary>
    /// Reports the failure of the preceding validator with the code and message of <paramref name="error"/>.
    /// Without a code FluentValidation reports the name of its validator, e.g. <c>NotEmptyValidator</c>, which is not
    /// part of the API contract.
    /// </summary>
    /// <typeparam name="T">The validated type.</typeparam>
    /// <typeparam name="TProperty">The type of the validated property.</typeparam>
    /// <param name="rule">The rule whose last validator gets the error.</param>
    /// <param name="error">The error with the stable code.</param>
    /// <returns>The same <paramref name="rule"/> for chaining.</returns>
    public static IRuleBuilderOptions<T, TProperty> WithError<T, TProperty>(
        this IRuleBuilderOptions<T, TProperty> rule,
        Error error) =>
        rule.WithErrorCode(error.Code).WithMessage(error.Message);
}
