// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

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

    /// <summary>
    /// The validation problem for a single route id that is <see cref="Guid.Empty"/>, or <see langword="null"/> when it is usable.
    /// </summary>
    public static IResult? EmptyIdProblem(Guid? value, string propertyName)
    {
        return value == Guid.Empty
            ? new ValidationError([AppErrors.AdminFilters.EmptyId with { PropertyName = propertyName }]).ToProblemResult()
            : null;
    }

    // Missing JSON properties bind to null here; non-nullable fields would silently get default values instead.
    public static void AddIfMissing<T>(T? value, string propertyName, List<Error> errors)
        where T : struct
    {
        if (value is null)
        {
            errors.Add(AppErrors.AdminCommands.FieldRequired with { PropertyName = propertyName });
        }
    }

    // A single required enum name: missing or blank is FieldRequired, anything but an exact member name is the given error.
    public static void AddIfMissingOrInvalidEnum<TEnum>(
        string? value,
        string propertyName,
        Error error,
        List<Error> errors)
        where TEnum : struct, Enum
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            errors.Add(AppErrors.AdminCommands.FieldRequired with { PropertyName = propertyName });
        }
        else if (!TryParseEnum<TEnum>(value.Trim(), out _))
        {
            errors.Add(error with { PropertyName = propertyName });
        }
    }

    public static void AddIfInvalidEnum<TEnum>(
        string[]? values,
        string propertyName,
        Error error,
        List<Error> errors)
        where TEnum : struct, Enum
    {
        var names = SplitValues(values);
        if (names is null)
        {
            return;
        }

        foreach (var name in names)
        {
            if (!TryParseEnum<TEnum>(name, out _))
            {
                errors.Add(error with { PropertyName = propertyName });
                return;
            }
        }
    }

    public static bool TryParseEnum<TEnum>(string? value, out TEnum result)
        where TEnum : struct, Enum
    {
        // Enum.TryParse also accepts numbers and comma-combined names (OR-ed into another member),
        // so only an exact member name is accepted.
        var name = Enum.GetNames<TEnum>()
            .FirstOrDefault(candidate => string.Equals(candidate, value, StringComparison.OrdinalIgnoreCase));

        result = name is null ? default : Enum.Parse<TEnum>(name);
        return name is not null;
    }

    public static TEnum[]? ParseEnums<TEnum>(string[]? values)
        where TEnum : struct, Enum
    {
        return SplitValues(values)?
            .Select(name => TryParseEnum<TEnum>(name, out var result)
                ? result
                : throw new ArgumentException($"'{name}' is not a valid {typeof(TEnum).Name}.", nameof(values)))
            .Distinct()
            .ToArray();
    }

    /// <summary>
    /// Flattens repeated query parameters and comma-separated lists into individual trimmed names.
    /// </summary>
    /// <returns>The names, or <see langword="null"/> when no non-empty name was supplied.</returns>
    private static string[]? SplitValues(string[]? values)
    {
        var names = values?
            .SelectMany(value => (value ?? string.Empty).Split(
                ',',
                StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            .ToArray();

        return names is { Length: > 0 } ? names : null;
    }

    public static IResult? ToProblemResultOrNull(this List<Error> errors)
    {
        return errors.Count == 0 ? null : new ValidationError([.. errors]).ToProblemResult();
    }
}
