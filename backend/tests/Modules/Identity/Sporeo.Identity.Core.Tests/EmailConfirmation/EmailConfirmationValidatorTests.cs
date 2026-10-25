using FluentAssertions;
using Sporeo.Identity.Core.Accounts;
using Sporeo.Identity.Core.EmailConfirmation.Commands.ConfirmEmail;
using Sporeo.Identity.Core.EmailConfirmation.Commands.ResendEmailConfirmation;

namespace Sporeo.Identity.Core.Tests.EmailConfirmation;

public sealed class EmailConfirmationValidatorTests
{
    private readonly ResendEmailConfirmationCommandValidator _resendValidator = new();
    private readonly ConfirmEmailCommandValidator _confirmValidator = new();

    [Theory]
    [InlineData("player@sporeo.local")]
    [InlineData("  player@sporeo.local  ")]
    public void ResendEmailConfirmation_WithValidAddress_ShouldPass(string email)
    {
        _resendValidator.Validate(new ResendEmailConfirmationCommand(email)).IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("not-an-address")]
    public void ResendEmailConfirmation_WithInvalidAddress_ShouldFailOnEmail(string email)
    {
        var result = _resendValidator.Validate(new ResendEmailConfirmationCommand(email));

        result.Errors.Should().NotBeEmpty()
            .And.OnlyContain(error => error.PropertyName == nameof(ResendEmailConfirmationCommand.Email));
    }

    [Fact]
    public void ResendEmailConfirmation_WithTooLongAddress_ShouldFail()
    {
        var email = new string('a', AccountRules.EmailMaxLength) + "@sporeo.local";

        _resendValidator.Validate(new ResendEmailConfirmationCommand(email)).IsValid.Should().BeFalse();
    }

    [Fact]
    public void ConfirmEmail_WithAllValues_ShouldPass()
    {
        _confirmValidator.Validate(new ConfirmEmailCommand(Guid.NewGuid(), "token")).IsValid.Should().BeTrue();
    }

    [Fact]
    public void ConfirmEmail_WithMissingValues_ShouldFailOnEachField()
    {
        var result = _confirmValidator.Validate(new ConfirmEmailCommand(Guid.Empty, ""));

        result.Errors.Select(error => error.PropertyName).Should().BeEquivalentTo(
            nameof(ConfirmEmailCommand.UserId),
            nameof(ConfirmEmailCommand.Token));
    }
}
