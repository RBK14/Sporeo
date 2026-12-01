// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using Sporeo.BuildingBlocks.Api.Problems;
using Sporeo.BuildingBlocks.Domain.Results;

namespace Sporeo.BuildingBlocks.Api.Tests.Problems;

public sealed class ErrorCodeCatalogTests
{
    [Fact]
    public void Create_ShouldReadErrorsAndCodeConstantsOfNestedClasses()
    {
        var catalog = ErrorCodeCatalog.Create("Test", typeof(TestErrors));

        catalog.Entries.Should().Contain([
            new ErrorCodeEntry("Widget.Busy", "The widget is busy."),
            new ErrorCodeEntry("Widget.NotFound", null),
            new ErrorCodeEntry("Widget.Part.Missing", "A part is missing.")
        ]);
    }

    [Fact]
    public void Create_ShouldSkipFieldsThatAreNoCodes()
    {
        var catalog = ErrorCodeCatalog.Create("Test", typeof(TestErrors));

        catalog.Codes.Should().NotContain(["10", "Not a code", string.Empty]);
    }

    [Fact]
    public void Create_ShouldAddTheSharedCodes()
    {
        var catalog = ErrorCodeCatalog.Create("Test");

        catalog.Codes.Should().Contain([
            ApiErrors.Auth.Unauthorized.Code,
            ApiErrors.Request.NotFound.Code,
            ApiErrors.Server.Unexpected.Code,
            Error.NullValue.Code,
            new ValidationError([]).Code
        ]);
    }

    [Fact]
    public void Create_ShouldKeepEachCodeOnceWithItsMessage()
    {
        var catalog = ErrorCodeCatalog.Create("Test", typeof(TestErrors), typeof(OtherErrors));

        catalog.Entries.Should().ContainSingle(entry => entry.Code == "Widget.NotFound")
            .Which.Description.Should().Be("The widget was not found.");
        catalog.Codes.Should().BeInAscendingOrder(StringComparer.Ordinal);
    }

    [Fact]
    public void SchemaNames_ShouldBePrefixedWithTheService()
    {
        var catalog = ErrorCodeCatalog.Create("Identity");

        catalog.ErrorCodeSchemaName.Should().Be("IdentityErrorCode");
        catalog.ProblemSchemaName.Should().Be("IdentityProblem");
        catalog.ValidationProblemSchemaName.Should().Be("IdentityValidationProblem");
        catalog.FieldErrorSchemaName.Should().Be("IdentityFieldError");
    }

    private static class TestErrors
    {
        public const int MaxLength = 10;

        public const string Label = "Not a code";

        public static readonly Error None = Error.None;

        public static class Widget
        {
            public const string NotFoundCode = "Widget.NotFound";

            public static readonly Error Busy = new("Widget.Busy", "The widget is busy.");

            public static Error NotFound(int id) => new(NotFoundCode, $"Widget {id} was not found.");

            public static class Part
            {
                public static readonly Error Missing = new("Widget.Part.Missing", "A part is missing.");
            }
        }
    }

    private static class OtherErrors
    {
        public static readonly Error WidgetNotFound = new("Widget.NotFound", "The widget was not found.");
    }
}
