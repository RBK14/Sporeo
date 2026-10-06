using Sporeo.BuildingBlocks.Domain.Results;
using AppErrors = Sporeo.Fixtures.Application.Common.Errors;

namespace Sporeo.Fixtures.Api.Extensions;

/// <summary>
/// Validates admin request parameters that must be convertible into query filters before mapping.
/// Typed ids reject <see cref="Guid.Empty"/> by throwing and enum filters arrive as names,
/// so both are checked here; remaining rules live in the application validators.
/// </summary>
internal static class AdminRequestValidation
{
    public static void AddIfEmpty(Guid? value, string propertyName, List<Error> errors)
    {
        if (value == Guid.Empty)
        {
            errors.Add(AppErrors.AdminFilters.EmptyId with { PropertyName = propertyName });
        }
    }

    public static void AddIfInvalidEnum<TEnum>(
        string[]? values,
        string propertyName,
        Error error,
        List<Error> errors)
        where TEnum : struct, Enum
    {
        if (values is null)
        {
            return;
        }

        foreach (var value in values)
        {
            if (!TryParseEnum<TEnum>(value, out _))
            {
                errors.Add(error with { PropertyName = propertyName });
                return;
            }
        }
    }

    public static bool TryParseEnum<TEnum>(string? value, out TEnum result)
        where TEnum : struct, Enum
    {
        // Numeric strings parse to undefined values, so only defined names are accepted.
        return Enum.TryParse(value, ignoreCase: true, out result)
            && Enum.IsDefined(result)
            && !int.TryParse(value, out _);
    }

    public static TEnum[]? ParseEnums<TEnum>(string[]? values)
        where TEnum : struct, Enum
    {
        return values?.Select(value => Enum.Parse<TEnum>(value, ignoreCase: true)).ToArray();
    }

    public static IResult? ToProblemResultOrNull(this List<Error> errors)
    {
        return errors.Count == 0 ? null : new ValidationError([.. errors]).ToProblemResult();
    }
}
