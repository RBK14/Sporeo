// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using Sporeo.Identity.AdminCli;

namespace Sporeo.Identity.AdminCli.Tests;

public sealed class AdminCliParserTests
{
    private const string Email = "admin@sporeo.app";

    [Theory]
    [InlineData("--grant-admin", AdminCliCommandKind.GrantAdmin)]
    [InlineData("--revoke-admin", AdminCliCommandKind.RevokeAdmin)]
    public void Parse_RoleCommand_ShouldReadTheAddress(string option, AdminCliCommandKind kind)
    {
        var result = AdminCliParser.Parse([option, Email]);

        result.Error.Should().BeNull();
        result.Command.Should().Be(new AdminCliCommand(kind, Email));
    }

    [Fact]
    public void Parse_CreateAdmin_ShouldUseTheDefaultDisplayName()
    {
        var result = AdminCliParser.Parse(["--create-admin", Email]);

        result.Command.Should().Be(new AdminCliCommand(AdminCliCommandKind.CreateAdmin, Email, AdminCliParser.DefaultDisplayName));
    }

    [Theory]
    [InlineData("--create-admin", Email, "--display-name", "Ops Team")]
    [InlineData("--display-name", "Ops Team", "--create-admin", Email)]
    public void Parse_CreateAdminWithDisplayName_ShouldReadItInAnyOrder(params string[] args)
    {
        var result = AdminCliParser.Parse(args);

        result.Command.Should().Be(new AdminCliCommand(AdminCliCommandKind.CreateAdmin, Email, "Ops Team"));
    }

    [Fact]
    public void Parse_ShouldLeaveTheOtherArgumentsToTheHost()
    {
        var result = AdminCliParser.Parse(["--environment", "Production", "--grant-admin", Email, "--applicationName=Sporeo"]);

        result.HostArgs.Should().Equal("--environment", "Production", "--applicationName=Sporeo");
    }

    [Theory]
    [InlineData]
    [InlineData("--environment", "Production")]
    [InlineData("--grant-admin")]
    [InlineData("--grant-admin", "--environment", "Production")]
    [InlineData("--create-admin", Email, "--display-name")]
    [InlineData("--grant-admin", Email, "--revoke-admin", Email)]
    [InlineData("--grant-admin", Email, "--display-name", "Ops")]
    [InlineData("--display-name", "Ops")]
    [InlineData("--create-admin", Email, "--display-name", "A", "--display-name", "B")]
    public void Parse_WithInvalidArguments_ShouldReportAnError(params string[] args)
    {
        var result = AdminCliParser.Parse(args);

        result.Command.Should().BeNull();
        result.Error.Should().NotBeNullOrWhiteSpace();
    }
}
