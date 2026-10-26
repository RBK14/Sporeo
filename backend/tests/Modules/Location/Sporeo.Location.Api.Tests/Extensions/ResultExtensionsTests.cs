using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Sporeo.BuildingBlocks.Api.Problems;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Location.Api.Extensions;
using Errors = Sporeo.Location.Core.Common.Errors;

namespace Sporeo.Location.Api.Tests.Extensions;

public sealed class ResultExtensionsTests
{
    public static TheoryData<string, int> SearchErrors => new()
    {
        { Errors.Search.InputRequired.Code, StatusCodes.Status400BadRequest },
        { Errors.Search.InputTooLong.Code, StatusCodes.Status400BadRequest },
        { Errors.Search.SessionTokenRequired.Code, StatusCodes.Status400BadRequest },
        { Errors.Search.InvalidSessionToken.Code, StatusCodes.Status400BadRequest },
        { Errors.Search.PlaceIdRequired.Code, StatusCodes.Status400BadRequest },
        { Errors.Search.InvalidPlaceId.Code, StatusCodes.Status400BadRequest },
        { Errors.Search.InvalidLanguageCode.Code, StatusCodes.Status400BadRequest },
        { Errors.Search.InvalidRequest.Code, StatusCodes.Status400BadRequest },
        { Errors.Search.PlaceNotFound.Code, StatusCodes.Status404NotFound },
        { Errors.Search.RateLimited.Code, StatusCodes.Status503ServiceUnavailable },
        { Errors.Search.ProviderUnavailable.Code, StatusCodes.Status503ServiceUnavailable },
        { Errors.Search.ProviderRejected.Code, StatusCodes.Status502BadGateway },
        { Errors.Search.ParseError.Code, StatusCodes.Status502BadGateway },
        { "Unknown.Error", StatusCodes.Status500InternalServerError }
    };

    [Theory]
    [MemberData(nameof(SearchErrors))]
    public async Task ToProblemResult_WithSearchError_ShouldMapToStatusCodeAndCode(string code, int expectedStatusCode)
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
            Errors.Search.InvalidSessionToken with { PropertyName = "SessionToken" }
        ]);

        var context = await ExecuteAsync(error.ToProblemResult());

        context.Response.StatusCode.Should().Be(StatusCodes.Status400BadRequest);

        context.Response.Body.Position = 0;
        using var body = await JsonDocument.ParseAsync(context.Response.Body);
        body.RootElement.GetProperty("errors").GetProperty("sessionToken").EnumerateArray()
            .Select(fieldError => fieldError.GetProperty("code").GetString())
            .Should().Equal("Search.InvalidSessionToken");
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
