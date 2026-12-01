// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Sporeo.BuildingBlocks.Api.Problems;
using Sporeo.BuildingBlocks.Domain.Results;

namespace Sporeo.BuildingBlocks.Api.Tests.Problems;

public sealed class CodedProblemDetailsTests
{
    [Theory]
    [InlineData(StatusCodes.Status400BadRequest, "Request.Invalid")]
    [InlineData(StatusCodes.Status401Unauthorized, "Auth.Unauthorized")]
    [InlineData(StatusCodes.Status403Forbidden, "Auth.Forbidden")]
    [InlineData(StatusCodes.Status404NotFound, "Request.NotFound")]
    [InlineData(StatusCodes.Status405MethodNotAllowed, "Request.MethodNotAllowed")]
    [InlineData(StatusCodes.Status413PayloadTooLarge, "Request.TooLarge")]
    [InlineData(StatusCodes.Status415UnsupportedMediaType, "Request.UnsupportedMediaType")]
    [InlineData(StatusCodes.Status429TooManyRequests, "Request.TooManyRequests")]
    [InlineData(StatusCodes.Status422UnprocessableEntity, "Request.Invalid")]
    [InlineData(StatusCodes.Status500InternalServerError, "Server.Unexpected")]
    [InlineData(StatusCodes.Status503ServiceUnavailable, "Server.Unexpected")]
    public async Task ProblemWithoutCode_ShouldGetTheCodeOfItsStatus(int status, string expectedCode)
    {
        using var body = await WriteAsync(new ProblemDetails { Status = status });

        body.RootElement.GetProperty("code").GetString().Should().Be(expectedCode);
    }

    [Fact]
    public async Task ProblemWithCode_ShouldKeepIt()
    {
        var problem = new ProblemDetails { Status = StatusCodes.Status429TooManyRequests };
        problem.Extensions["code"] = "Search.TooManyRequests";

        using var body = await WriteAsync(problem);

        body.RootElement.GetProperty("code").GetString().Should().Be("Search.TooManyRequests");
    }

    [Fact]
    public async Task ProblemWithoutStatus_ShouldGetTheCodeOfTheResponseStatus()
    {
        using var body = await WriteAsync(new ProblemDetails(), responseStatus: StatusCodes.Status401Unauthorized);

        body.RootElement.GetProperty("code").GetString().Should().Be("Auth.Unauthorized");
    }

    [Fact]
    public async Task CustomCodes_ShouldReplaceTheSharedOnes()
    {
        var routeNotFound = new Error("Gateway.RouteNotFound", "No route matches the request.");

        using var body = await WriteAsync(
            new ProblemDetails { Status = StatusCodes.Status404NotFound },
            codeForStatus: status => status == StatusCodes.Status404NotFound ? routeNotFound : ApiErrors.ForStatus(status));

        body.RootElement.GetProperty("code").GetString().Should().Be("Gateway.RouteNotFound");
    }

    private static async Task<JsonDocument> WriteAsync(
        ProblemDetails problem,
        int? responseStatus = null,
        Func<int, Error?>? codeForStatus = null)
    {
        var services = new ServiceCollection()
            .AddLogging()
            .AddCodedProblemDetails(codeForStatus)
            .BuildServiceProvider();

        var context = new DefaultHttpContext { RequestServices = services };
        context.Response.Body = new MemoryStream();
        context.Response.StatusCode = responseStatus ?? problem.Status ?? StatusCodes.Status500InternalServerError;

        var written = await services.GetRequiredService<IProblemDetailsService>().TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = problem
        });

        written.Should().BeTrue();
        context.Response.Body.Position = 0;
        return await JsonDocument.ParseAsync(context.Response.Body);
    }
}
