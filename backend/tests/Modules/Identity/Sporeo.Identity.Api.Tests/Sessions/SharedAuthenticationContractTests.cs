// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using Sporeo.BuildingBlocks.Api.Authentication;
using Sporeo.Identity.Core.Accounts;
using Sporeo.Identity.Infrastructure.Configuration;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Sporeo.Identity.Api.Tests.Sessions;

/// <summary>
/// The building blocks repeat the names the Identity service writes into access tokens, because they do not
/// reference it. These tests keep both sides from drifting apart: a mismatch would reject every token with 401 or 403.
/// </summary>
public sealed class SharedAuthenticationContractTests
{
    [Fact]
    public void AdminRole_ShouldMatchIdentityRole() =>
        AuthorizationPolicies.AdminRole.Should().Be(Roles.Admin);

    [Fact]
    public void Audience_ShouldMatchIssuedAudience() =>
        new JwtAuthenticationOptions().Audience.Should().Be(new IdentityTokenOptions().Audience);

    [Fact]
    public void ClaimTypes_ShouldMatchIssuedClaims()
    {
        SporeoClaimTypes.Subject.Should().Be(Claims.Subject);
        SporeoClaimTypes.Email.Should().Be(Claims.Email);
        SporeoClaimTypes.Role.Should().Be(Claims.Role);
    }
}
