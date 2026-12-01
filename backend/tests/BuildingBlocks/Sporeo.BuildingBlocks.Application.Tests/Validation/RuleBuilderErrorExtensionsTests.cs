// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using FluentValidation;
using Sporeo.BuildingBlocks.Application.Validation;
using Sporeo.BuildingBlocks.Domain.Results;

namespace Sporeo.BuildingBlocks.Application.Tests.Validation;

public sealed class RuleBuilderErrorExtensionsTests
{
    private static readonly Error NameRequired = new("Widget.NameRequired", "The name is required.");
    private static readonly Error NameTooLong = new("Widget.NameTooLong", "The name is too long.");

    [Theory]
    [InlineData("", "Widget.NameRequired", "The name is required.")]
    [InlineData("abcdef", "Widget.NameTooLong", "The name is too long.")]
    public void WithError_ShouldReportTheCodeAndMessageOfTheError(string name, string code, string message)
    {
        var failure = new WidgetValidator().Validate(new Widget(name)).Errors.Should().ContainSingle().Subject;

        failure.ErrorCode.Should().Be(code);
        failure.ErrorMessage.Should().Be(message);
    }

    private sealed record Widget(string Name);

    private sealed class WidgetValidator : AbstractValidator<Widget>
    {
        public WidgetValidator()
        {
            RuleFor(widget => widget.Name)
                .Cascade(CascadeMode.Stop)
                .NotEmpty().WithError(NameRequired)
                .MaximumLength(5).WithError(NameTooLong);
        }
    }
}
