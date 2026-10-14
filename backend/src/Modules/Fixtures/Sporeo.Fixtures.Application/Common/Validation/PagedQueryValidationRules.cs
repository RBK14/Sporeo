using FluentValidation;
using Sporeo.Fixtures.Application.Common.ExternalProviders;
using Sporeo.BuildingBlocks.Application.Pagination;
using Sporeo.Fixtures.Application.Fixtures.Queries.Common;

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
        validator.RuleFor(query => paginationSelector(query).PageNumber)
            .GreaterThanOrEqualTo(1)
            .WithErrorCode("Pagination.InvalidPageNumber")
            .WithMessage("PageNumber must be greater than or equal to 1.");

        validator.RuleFor(query => paginationSelector(query).PageSize)
            .InclusiveBetween(1, MaxPageSize)
            .WithErrorCode("Pagination.InvalidPageSize")
            .WithMessage($"Page size must be between 1 and {MaxPageSize}.");
    }

    public static void ApplyFixtureFilterRules<T>(
        AbstractValidator<T> validator,
        Func<T, FixtureFilters> filtersSelector)
    {
        ApplyDateRangeRule(
            validator,
            query => filtersSelector(query).DateFrom,
            query => filtersSelector(query).DateTo,
            "FixtureFilters.InvalidDateRange");
    }

    public static void ApplyDateRangeRule<T>(
        AbstractValidator<T> validator,
        Func<T, DateTimeOffset?> dateFromSelector,
        Func<T, DateTimeOffset?> dateToSelector,
        string errorCode)
    {
        validator.RuleFor(query => query)
            .Must(query =>
                dateFromSelector(query) is not { } dateFrom
                || dateToSelector(query) is not { } dateTo
                || dateFrom <= dateTo)
            .WithName("DateRange")
            .WithErrorCode(errorCode)
            .WithMessage("DateFrom must be less than or equal to DateTo.");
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
            .WithErrorCode(Errors.AdminFilters.UnknownProvider.Code)
            .WithMessage(Errors.AdminFilters.UnknownProvider.Message);
    }
}
