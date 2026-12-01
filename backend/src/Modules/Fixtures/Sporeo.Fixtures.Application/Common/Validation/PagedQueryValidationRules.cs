// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentValidation;
using Sporeo.BuildingBlocks.Application.Pagination;
using Sporeo.BuildingBlocks.Application.Validation;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Common.ExternalProviders;

namespace Sporeo.Fixtures.Application.Common.Validation;

/// <summary>
/// Shared FluentValidation rules for fixture query contracts.
/// </summary>
internal static class PagedQueryValidationRules
{
    public const int MaxPageSize = 100;
    public const int MaxFilterTextLength = 100;

    public static void ApplyPaginationRules<T>(
        AbstractValidator<T> validator,
        Func<T, PaginationParams> paginationSelector)
    {
        validator.RuleFor(query => paginationSelector(query))
            .NotNull()
            .OverridePropertyName("Pagination")
            .WithError(Errors.Pagination.Required);

        validator.RuleFor(query => paginationSelector(query).PageNumber)
            .GreaterThanOrEqualTo(1)
            .WithError(Errors.Pagination.InvalidPageNumber);

        validator.RuleFor(query => paginationSelector(query).PageSize)
            .InclusiveBetween(1, MaxPageSize)
            .WithError(Errors.Pagination.InvalidPageSize);
    }

    public static void ApplyDateRangeRule<T>(
        AbstractValidator<T> validator,
        Func<T, DateTimeOffset?> dateFromSelector,
        Func<T, DateTimeOffset?> dateToSelector,
        Error error)
    {
        validator.RuleFor(query => query)
            .Must(query =>
                dateFromSelector(query) is not { } dateFrom
                || dateToSelector(query) is not { } dateTo
                || dateFrom <= dateTo)
            .WithName("DateRange")
            .WithError(error);
    }

    public static void ApplyMaxLengthRule<T>(
        AbstractValidator<T> validator,
        Func<T, string?> selector,
        string propertyName,
        string errorCode)
    {
        validator.RuleFor(query => selector(query))
            .MaximumLength(MaxFilterTextLength)
            .OverridePropertyName(propertyName)
            .WithErrorCode(errorCode)
            .WithMessage($"{propertyName} must not exceed {MaxFilterTextLength} characters.");
    }

    /// <summary>
    /// Adds a rule rejecting a provider key filter that does not belong to a supported provider.
    /// </summary>
    /// <param name="validator">The validator to configure.</param>
    /// <param name="selector">Selects the provider key filter; <see langword="null"/> means no filter.</param>
    /// <param name="propertyName">The property name reported in validation errors.</param>
    public static void ApplyKnownProviderRule<T>(
        AbstractValidator<T> validator,
        Func<T, string?> selector,
        string propertyName)
    {
        validator.RuleFor(query => selector(query))
            .Must(key => key is null || KnownExternalProviders.IsKnown(key))
            .OverridePropertyName(propertyName)
            .WithError(Errors.AdminFilters.UnknownProvider);
    }
}
