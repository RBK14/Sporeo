using FluentAssertions;
using Sporeo.Identity.Core.Accounts;
using Sporeo.Identity.Core.Passwords.Commands.RequestPasswordReset;
using Sporeo.Identity.Core.Passwords.Commands.ResetPassword;

namespace Sporeo.Identity.Core.Tests.Passwords;

public sealed class PasswordResetValidatorTests
{
    private readonly RequestPasswordResetCommandValidator _requestValidator = new();
    private readonly ResetPasswordCommandValidator _resetValidator = new();

    [Theory]
    [InlineData("player@sporeo.local")]
    [InlineData("  player@sporeo.local  ")]
    public void RequestPasswordReset_WithValidAddress_ShouldPass(string email)
    {
        _requestValidator.Validate(new RequestPasswordResetCommand(email)).IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("not-an-address")]
    public void RequestPasswordReset_WithInvalidAddress_ShouldFailOnEmail(string email)
    {
        var result = _requestValidator.Validate(new RequestPasswordResetCommand(email));

        result.Errors.Should().NotBeEmpty()
            .And.OnlyContain(error => error.PropertyName == nameof(RequestPasswordResetCommand.Email));
    }

    [Fact]
    public void RequestPasswordReset_WithTooLongAddress_ShouldFail()
    {
        var email = new string('a', AccountRules.EmailMaxLength) + "@sporeo.local";

        _requestValidator.Validate(new RequestPasswordResetCommand(email)).IsValid.Should().BeFalse();
    }

    [Fact]
    public void ResetPassword_WithAllValues_ShouldPass()
    {
        _resetValidator.Validate(new ResetPasswordCommand(Guid.NewGuid(), "token", "NewPlayer123"))
            .IsValid.Should().BeTrue();
    }

    [Fact]
    public void ResetPassword_WithMissingValues_ShouldFailOnEachField()
    {
        var result = _resetValidator.Validate(new ResetPasswordCommand(Guid.Empty, "", ""));

        result.Errors.Select(error => error.PropertyName).Should().BeEquivalentTo(
            nameof(ResetPasswordCommand.UserId),
            nameof(ResetPasswordCommand.Token),
            nameof(ResetPasswordCommand.NewPassword));
    }
}
