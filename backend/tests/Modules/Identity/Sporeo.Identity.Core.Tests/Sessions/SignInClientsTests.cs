// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using Sporeo.Identity.Core.Accounts;
using Sporeo.Identity.Core.Sessions;

namespace Sporeo.Identity.Core.Tests.Sessions;

public sealed class SignInClientsTests
{
    private static readonly string[] AdminRoles = [Roles.Admin, Roles.User];

    [Fact]
    public void RolesFor_Web_ShouldKeepAdmin()
    {
        SignInClients.RolesFor(SignInClients.Web, AdminRoles)
            .Should().BeEquivalentTo([Roles.Admin, Roles.User]);
    }

    [Theory]
    [InlineData(SignInClients.Mobile)]
    [InlineData("unknown-client")]
    [InlineData("SPOREO-WEB")]
    [InlineData("")]
    [InlineData(null)]
    public void RolesFor_OtherClients_ShouldDropAdmin(string? clientId)
    {
        SignInClients.RolesFor(clientId, AdminRoles)
            .Should().BeEquivalentTo([Roles.User]);
    }
}
