// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentValidation;

namespace Sporeo.Fixtures.Application.Common.Validation;

internal static class CommandValidationRules
{
    // Keeps values within their stored column length (Domain.Common.FieldLengths), so they fail with 400 instead of a database error.
    public static IRuleBuilderOptions<T, string?> WithinLength<T>(this IRuleBuilder<T, string?> rule, int maxLength) =>
        rule.MaximumLength(maxLength)
            .WithErrorCode(Errors.AdminCommands.ValueTooLongCode)
            .WithMessage($"The value must be at most {maxLength} characters long.");
}
