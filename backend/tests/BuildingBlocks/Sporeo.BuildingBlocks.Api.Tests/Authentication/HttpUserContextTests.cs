// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Security.Claims;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Sporeo.BuildingBlocks.Api.Authentication;

namespace Sporeo.BuildingBlocks.Api.Tests.Authentication;

public class HttpUserContextTests
{
    [Fact]
    public void UserId_ShouldReturnSubject_WhenUserIsAuthenticated()
    {
        var userId = Guid.NewGuid();
        var context = CreateContext(Authenticated(new Claim(SporeoClaimTypes.Subject, userId.ToString())));

        context.IsAuthenticated.Should().BeTrue();
        context.UserId.Should().Be(userId);
    }

    [Fact]
    public void UserId_ShouldThrow_WhenUserIsAnonymous()
    {
        var context = CreateContext(new ClaimsPrincipal(new ClaimsIdentity()));

        context.IsAuthenticated.Should().BeFalse();
        var act = () => context.UserId;
        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void IsAuthenticated_ShouldBeFalse_WhenThereIsNoHttpContext()
    {
        var context = new HttpUserContext(new HttpContextAccessor());

        context.IsAuthenticated.Should().BeFalse();
        var act = () => context.UserId;
        act.Should().Throw<InvalidOperationException>();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("not-a-guid")]
    [InlineData("00000000-0000-0000-0000-000000000000")]
    public void UserId_ShouldThrow_WhenSubjectIsMissingOrInvalid(string? subject)
    {
        var claims = subject is null
            ? [new Claim(SporeoClaimTypes.Email, "user@sporeo.test")]
            : new[] { new Claim(SporeoClaimTypes.Subject, subject) };
        var context = CreateContext(Authenticated(claims));

        context.IsAuthenticated.Should().BeTrue();
        var act = () => context.UserId;
        act.Should().Throw<InvalidOperationException>();
    }

    private static ClaimsPrincipal Authenticated(params Claim[] claims) =>
        new(new ClaimsIdentity(claims, authenticationType: "Test"));

    private static HttpUserContext CreateContext(ClaimsPrincipal user) =>
        new(new HttpContextAccessor { HttpContext = new DefaultHttpContext { User = user } });
}
