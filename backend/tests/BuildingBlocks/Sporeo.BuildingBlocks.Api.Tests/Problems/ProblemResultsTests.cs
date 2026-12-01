// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Sporeo.BuildingBlocks.Api.Problems;
using Sporeo.BuildingBlocks.Domain.Results;

namespace Sporeo.BuildingBlocks.Api.Tests.Problems;

public sealed class ProblemResultsTests
{
    [Fact]
    public async Task ToValidationProblem_ShouldGiveEachFieldErrorItsCodeAndMessage()
    {
        var error = new ValidationError([
            new Error("Widget.NameRequired", "Name is required.") { PropertyName = "Name" },
            new Error("Widget.NameTooLong", "Name is too long.") { PropertyName = "Name" },
            new Error("Pagination.InvalidPageSize", "Page size is invalid.") { PropertyName = "Pagination.PageSize" }
        ]);

        using var body = await ExecuteAsync(ProblemResults.ToValidationProblem(error), StatusCodes.Status400BadRequest);

        var root = body.RootElement;
        root.GetProperty("code").GetString().Should().Be(error.Code);
        root.GetProperty("title").GetString().Should().Be(ProblemResults.ValidationTitle);
        FieldErrors(root, "name").Should().Equal(
            ("Widget.NameRequired", "Name is required."),
            ("Widget.NameTooLong", "Name is too long."));
        FieldErrors(root, "pagination.pageSize").Should().Equal(("Pagination.InvalidPageSize", "Page size is invalid."));
        root.TryGetProperty("codes", out _).Should().BeFalse();
    }

    [Fact]
    public async Task ToValidationProblem_WithErrorOfNoField_ShouldKeyItByItsCode()
    {
        var error = new ValidationError([new Error("Widget.Inconsistent", "The widget is inconsistent.")]);

        using var body = await ExecuteAsync(ProblemResults.ToValidationProblem(error), StatusCodes.Status400BadRequest);

        FieldErrors(body.RootElement, "Widget.Inconsistent").Should().Equal(
            ("Widget.Inconsistent", "The widget is inconsistent."));
    }

    [Fact]
    public async Task ToProblem_ShouldWriteTheCodeAndTheMessage()
    {
        var error = new Error("Widget.NotFound", "The widget was not found.");

        using var body = await ExecuteAsync(ProblemResults.ToProblem(error, StatusCodes.Status404NotFound), StatusCodes.Status404NotFound);

        body.RootElement.GetProperty("code").GetString().Should().Be("Widget.NotFound");
        body.RootElement.GetProperty("detail").GetString().Should().Be("The widget was not found.");
    }

    private static IEnumerable<(string? Code, string? Message)> FieldErrors(JsonElement problem, string field) =>
        problem.GetProperty("errors").GetProperty(field).EnumerateArray()
            .Select(fieldError => (fieldError.GetProperty("code").GetString(), fieldError.GetProperty("message").GetString()))
            .ToList();

    private static async Task<JsonDocument> ExecuteAsync(IResult result, int expectedStatusCode)
    {
        var services = new ServiceCollection()
            .AddLogging()
            .AddCodedProblemDetails()
            .BuildServiceProvider();

        var context = new DefaultHttpContext { RequestServices = services };
        context.Response.Body = new MemoryStream();

        await result.ExecuteAsync(context);

        context.Response.StatusCode.Should().Be(expectedStatusCode);
        context.Response.ContentType.Should().StartWith("application/problem+json");
        context.Response.Body.Position = 0;
        return await JsonDocument.ParseAsync(context.Response.Body);
    }
}
