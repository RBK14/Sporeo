// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Identity.Core.Common;
using Sporeo.Identity.Infrastructure.Accounts;

namespace Sporeo.Identity.Infrastructure.Tests.Accounts;

public sealed class IdentityErrorTranslatorTests
{
    private static readonly IdentityErrorDescriber Describer = new();

    [Fact]
    public void Translate_DuplicateEmail_ShouldReturnEmailTaken()
    {
        var error = IdentityErrorTranslator.Translate(
            IdentityResult.Failed(Describer.DuplicateUserName("a@b.c"), Describer.DuplicateEmail("a@b.c")));

        error.Should().Be(Errors.Account.EmailTaken);
    }

    [Fact]
    public void Translate_PasswordRules_ShouldReturnOneFieldErrorPerRule()
    {
        var error = IdentityErrorTranslator.Translate(
            IdentityResult.Failed(Describer.PasswordTooShort(8), Describer.PasswordRequiresDigit()));

        var validationError = error.Should().BeOfType<ValidationError>().Subject;
        validationError.Errors.Should().HaveCount(2)
            .And.OnlyContain(fieldError =>
                fieldError.Code == Errors.Account.InvalidPasswordCode && fieldError.PropertyName == "Password");
        validationError.Errors.Select(fieldError => fieldError.Message)
            .Should().Contain(Describer.PasswordTooShort(8).Description);
    }

    [Fact]
    public void Translate_PasswordRulesWithAnotherField_ShouldReportThemUnderThatField()
    {
        var error = IdentityErrorTranslator.Translate(
            IdentityResult.Failed(Describer.PasswordTooShort(8)),
            passwordField: "NewPassword");

        error.Should().BeOfType<ValidationError>().Subject.Errors.Should().ContainSingle()
            .Which.PropertyName.Should().Be("NewPassword");
    }

    [Fact]
    public void Translate_InvalidEmailAndUserName_ShouldReturnSingleEmailFieldError()
    {
        var error = IdentityErrorTranslator.Translate(
            IdentityResult.Failed(Describer.InvalidUserName("x"), Describer.InvalidEmail("x")));

        error.Should().BeOfType<ValidationError>()
            .Which.Errors.Should().ContainSingle().Which.Should().Be(Errors.Account.InvalidEmail);
    }

    [Fact]
    public void Translate_UnexpectedError_ShouldThrow()
    {
        var act = () => IdentityErrorTranslator.Translate(IdentityResult.Failed(Describer.ConcurrencyFailure()));

        act.Should().Throw<InvalidOperationException>().WithMessage("*ConcurrencyFailure*");
    }

    [Fact]
    public void Translate_PasswordMismatch_ShouldThrow()
    {
        var act = () => IdentityErrorTranslator.Translate(IdentityResult.Failed(Describer.PasswordMismatch()));

        act.Should().Throw<InvalidOperationException>();
    }
}
