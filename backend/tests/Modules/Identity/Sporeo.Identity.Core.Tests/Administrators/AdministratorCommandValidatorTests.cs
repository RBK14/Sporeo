// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using Sporeo.Identity.Core.Accounts;
using Sporeo.Identity.Core.Administrators.Commands.CreateAdministrator;
using Sporeo.Identity.Core.Administrators.Commands.GrantAdministrator;
using Sporeo.Identity.Core.Administrators.Commands.RevokeAdministrator;

namespace Sporeo.Identity.Core.Tests.Administrators;

public sealed class AdministratorCommandValidatorTests
{
    private readonly CreateAdministratorCommandValidator _createValidator = new();
    private readonly GrantAdministratorCommandValidator _grantValidator = new();
    private readonly RevokeAdministratorCommandValidator _revokeValidator = new();

    [Theory]
    [InlineData("admin@sporeo.app")]
    [InlineData("  admin@sporeo.app  ")]
    public void EveryCommand_WithValidAddress_ShouldPass(string email)
    {
        _createValidator.Validate(new CreateAdministratorCommand(email, "Ops")).IsValid.Should().BeTrue();
        _grantValidator.Validate(new GrantAdministratorCommand(email)).IsValid.Should().BeTrue();
        _revokeValidator.Validate(new RevokeAdministratorCommand(email)).IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("not-an-address")]
    public void EveryCommand_WithInvalidAddress_ShouldFailOnEmail(string email)
    {
        _createValidator.Validate(new CreateAdministratorCommand(email, "Ops")).Errors
            .Should().NotBeEmpty().And.OnlyContain(error => error.PropertyName == "Email");
        _grantValidator.Validate(new GrantAdministratorCommand(email)).Errors
            .Should().NotBeEmpty().And.OnlyContain(error => error.PropertyName == "Email");
        _revokeValidator.Validate(new RevokeAdministratorCommand(email)).Errors
            .Should().NotBeEmpty().And.OnlyContain(error => error.PropertyName == "Email");
    }

    [Fact]
    public void EveryCommand_WithTooLongAddress_ShouldFail()
    {
        var email = new string('a', AccountRules.EmailMaxLength) + "@sporeo.app";

        _createValidator.Validate(new CreateAdministratorCommand(email, "Ops")).IsValid.Should().BeFalse();
        _grantValidator.Validate(new GrantAdministratorCommand(email)).IsValid.Should().BeFalse();
        _revokeValidator.Validate(new RevokeAdministratorCommand(email)).IsValid.Should().BeFalse();
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData(" A ")]
    public void CreateAdministrator_WithInvalidDisplayName_ShouldFailOnDisplayName(string displayName)
    {
        _createValidator.Validate(new CreateAdministratorCommand("admin@sporeo.app", displayName)).Errors
            .Should().NotBeEmpty()
            .And.OnlyContain(error => error.PropertyName == nameof(CreateAdministratorCommand.DisplayName));
    }

    [Fact]
    public void CreateAdministrator_WithTooLongDisplayName_ShouldFail()
    {
        var displayName = new string('a', AccountRules.DisplayNameMaxLength + 1);

        _createValidator.Validate(new CreateAdministratorCommand("admin@sporeo.app", displayName)).IsValid
            .Should().BeFalse();
    }
}
