using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Sporeo.Fixtures.Api.Extensions;
using AppErrors = Sporeo.Fixtures.Application.Common.Errors;
using DomainErrors = Sporeo.Fixtures.Domain.Common.Errors;

namespace Sporeo.Fixtures.Api.Tests.Extensions;

public sealed class ResultExtensionsTests
{
    [Fact]
    public async Task ToProblemResult_WithBusyLock_ShouldReturnServiceUnavailableWithRetryAfter()
    {
        var context = await ExecuteAsync(AppErrors.Locking.ResourceBusy.ToProblemResult());

        context.Response.StatusCode.Should().Be(StatusCodes.Status503ServiceUnavailable);
        context.Response.Headers.RetryAfter.ToString().Should().Be("5");

        context.Response.Body.Position = 0;
        using var body = await JsonDocument.ParseAsync(context.Response.Body);
        body.RootElement.GetProperty("code").GetString().Should().Be("Locking.ResourceBusy");
    }

    [Fact]
    public async Task ToProblemResult_WithConflict_ShouldNotAddRetryAfter()
    {
        var context = await ExecuteAsync(DomainErrors.Sport.Deleted.ToProblemResult());

        context.Response.StatusCode.Should().Be(StatusCodes.Status409Conflict);
        context.Response.Headers.ContainsKey("Retry-After").Should().BeFalse();
    }

    private static async Task<DefaultHttpContext> ExecuteAsync(IResult result)
    {
        var services = new ServiceCollection()
            .AddLogging()
            .AddProblemDetails()
            .BuildServiceProvider();

        var context = new DefaultHttpContext { RequestServices = services };
        context.Response.Body = new MemoryStream();

        await result.ExecuteAsync(context);

        return context;
    }
}
