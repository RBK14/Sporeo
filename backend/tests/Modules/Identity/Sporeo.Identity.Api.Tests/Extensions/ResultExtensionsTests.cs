// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Sporeo.BuildingBlocks.Api.Problems;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Identity.Api.Extensions;
using Sporeo.Identity.Core.Common;

namespace Sporeo.Identity.Api.Tests.Extensions;

public sealed class ResultExtensionsTests
{
    public static TheoryData<string, int> IdentityErrors => new()
    {
        { Errors.Account.EmailTaken.Code, StatusCodes.Status409Conflict },
        { Errors.Profile.NotFound.Code, StatusCodes.Status404NotFound },
        { Errors.Account.IncorrectPassword.Code, StatusCodes.Status400BadRequest },
        { Errors.Account.LastAdministrator.Code, StatusCodes.Status409Conflict },
        { Errors.SignIn.LockedOut.Code, StatusCodes.Status403Forbidden },
        { "Unknown.Error", StatusCodes.Status500InternalServerError }
    };

    [Theory]
    [MemberData(nameof(IdentityErrors))]
    public async Task ToProblemResult_WithIdentityError_ShouldMapToStatusCodeAndCode(string code, int expectedStatusCode)
    {
        var context = await ExecuteAsync(new Error(code, "message").ToProblemResult());

        context.Response.StatusCode.Should().Be(expectedStatusCode);

        context.Response.Body.Position = 0;
        using var body = await JsonDocument.ParseAsync(context.Response.Body);
        body.RootElement.GetProperty("code").GetString().Should().Be(code);
    }

    [Fact]
    public async Task ToProblemResult_WithValidationError_ShouldReturnCamelCasedFieldErrorsWithCodes()
    {
        var error = new ValidationError([
            new Error("Account.InvalidEmail", "Email is invalid.") { PropertyName = "Email" }
        ]);

        var context = await ExecuteAsync(error.ToProblemResult());

        context.Response.StatusCode.Should().Be(StatusCodes.Status400BadRequest);

        context.Response.Body.Position = 0;
        using var body = await JsonDocument.ParseAsync(context.Response.Body);
        body.RootElement.GetProperty("errors").GetProperty("email").EnumerateArray()
            .Select(fieldError => fieldError.GetProperty("code").GetString())
            .Should().Equal("Account.InvalidEmail");
    }

    private static async Task<DefaultHttpContext> ExecuteAsync(IResult result)
    {
        var services = new ServiceCollection()
            .AddLogging()
            .AddCodedProblemDetails()
            .BuildServiceProvider();

        var context = new DefaultHttpContext { RequestServices = services };
        context.Response.Body = new MemoryStream();

        await result.ExecuteAsync(context);

        return context;
    }
}
