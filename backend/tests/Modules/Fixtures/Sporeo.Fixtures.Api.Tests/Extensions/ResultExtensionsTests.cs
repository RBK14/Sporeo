// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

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
    public async Task ToProblemResult_WithUnavailableCatalog_ShouldReturnServiceUnavailableWithRetryAfter()
    {
        var context = await ExecuteAsync(AppErrors.Catalog.Unavailable.ToProblemResult());

        context.Response.StatusCode.Should().Be(StatusCodes.Status503ServiceUnavailable);
        context.Response.Headers.RetryAfter.ToString().Should().Be("60");

        context.Response.Body.Position = 0;
        using var body = await JsonDocument.ParseAsync(context.Response.Body);
        body.RootElement.GetProperty("code").GetString().Should().Be("Catalog.Unavailable");
    }

    [Fact]
    public async Task ToProblemResult_WithConflict_ShouldNotAddRetryAfter()
    {
        var context = await ExecuteAsync(DomainErrors.Sport.Deleted.ToProblemResult());

        context.Response.StatusCode.Should().Be(StatusCodes.Status409Conflict);
        context.Response.Headers.ContainsKey("Retry-After").Should().BeFalse();
    }

    public static TheoryData<string, int> AdminCommandErrors => new()
    {
        { DomainErrors.Fixture.CancelledCannotBeUnlocked.Code, StatusCodes.Status409Conflict },
        { DomainErrors.Fixture.NotLinkedToProvider.Code, StatusCodes.Status409Conflict },
        { DomainErrors.League.NotLinkedToProvider.Code, StatusCodes.Status409Conflict },
        { DomainErrors.Venue.NotLinkedToProvider.Code, StatusCodes.Status409Conflict },
        { AppErrors.AdminCommands.FieldRequired.Code, StatusCodes.Status400BadRequest },
        { AppErrors.AdminCommands.ValueTooLongCode, StatusCodes.Status400BadRequest },
        { DomainErrors.Venue.Coordinates.InvalidLatitude.Code, StatusCodes.Status400BadRequest },
        { DomainErrors.Venue.Coordinates.InvalidLongitude.Code, StatusCodes.Status400BadRequest },
        { DomainErrors.Venue.Address.EmptyCountry.Code, StatusCodes.Status400BadRequest },
        { AppErrors.AdminCommands.PayloadRequired.Code, StatusCodes.Status400BadRequest },
        { AppErrors.Venue.GeocodingRetryEmpty.Code, StatusCodes.Status400BadRequest },
        { AppErrors.Venue.GeocodingRetryTooMany.Code, StatusCodes.Status400BadRequest },
        { AppErrors.AdminDashboard.RecentFixturesLimitOutOfRange.Code, StatusCodes.Status400BadRequest },
        { AppErrors.Fixture.SportIdRequired.Code, StatusCodes.Status400BadRequest },
        { AppErrors.Fixture.LeagueIdRequiredForSeason.Code, StatusCodes.Status400BadRequest },
        { AppErrors.Fixture.StartDateRequired.Code, StatusCodes.Status400BadRequest },
        { AppErrors.Fixture.InvalidStatus.Code, StatusCodes.Status400BadRequest },
        { DomainErrors.Fixture.InvalidStatusTransition.Code, StatusCodes.Status409Conflict },
        { DomainErrors.Fixture.Finished.Code, StatusCodes.Status409Conflict },
        { DomainErrors.League.InconsistentHierarchy.Code, StatusCodes.Status400BadRequest },
        { DomainErrors.Season.InconsistentHierarchy.Code, StatusCodes.Status400BadRequest },
        { DomainErrors.Sport.NotFoundCode, StatusCodes.Status404NotFound },
        { DomainErrors.Season.Deleted.Code, StatusCodes.Status409Conflict }
    };

    [Theory]
    [MemberData(nameof(AdminCommandErrors))]
    public async Task ToProblemResult_WithAdminCommandError_ShouldMapToStatusCode(string code, int expectedStatusCode)
    {
        var context = await ExecuteAsync(new Sporeo.BuildingBlocks.Domain.Results.Error(code, "message").ToProblemResult());

        context.Response.StatusCode.Should().Be(expectedStatusCode);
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
