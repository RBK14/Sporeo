using FluentAssertions;
using Sporeo.Identity.Core.Accounts.Commands.RegisterUser;

namespace Sporeo.Identity.Core.Tests.Accounts;

public sealed class RegisterUserCommandValidatorTests
{
    private const string Email = "player@sporeo.local";
    private const string Password = "Player123";
    private const string DisplayName = "Player";

    private readonly RegisterUserCommandValidator _sut = new();

    [Theory]
    [InlineData("Jo")]
    [InlineData("  Jo  ")]
    [InlineData("Ada Lovelace")]
    public void Validate_WithValidData_ShouldPass(string displayName)
    {
        _sut.Validate(new RegisterUserCommand(Email, Password, displayName)).IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_WithDisplayNameOfMaximumLength_ShouldPass()
    {
        _sut.Validate(new RegisterUserCommand(Email, Password, new string('a', 50))).IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-an-email")]
    public void Validate_WithInvalidEmail_ShouldFailOnEmail(string email)
    {
        var result = _sut.Validate(new RegisterUserCommand(email, Password, DisplayName));

        result.Errors.Should().NotBeEmpty()
            .And.OnlyContain(error => error.PropertyName == nameof(RegisterUserCommand.Email));
    }

    [Fact]
    public void Validate_WithTooLongEmail_ShouldFailOnEmail()
    {
        var email = new string('a', 245) + "@sporeo.local";

        var result = _sut.Validate(new RegisterUserCommand(email, Password, DisplayName));

        result.Errors.Should().Contain(error => error.PropertyName == nameof(RegisterUserCommand.Email));
    }

    [Fact]
    public void Validate_WithEmailOfMaximumLengthAfterTrimming_ShouldPass()
    {
        var email = "  " + new string('a', 243) + "@sporeo.local  ";

        _sut.Validate(new RegisterUserCommand(email, Password, DisplayName)).IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_WithWhitespaceEmail_ShouldFailOnEmail()
    {
        var result = _sut.Validate(new RegisterUserCommand("   ", Password, DisplayName));

        result.Errors.Should().NotBeEmpty()
            .And.OnlyContain(error => error.PropertyName == nameof(RegisterUserCommand.Email));
    }

    [Fact]
    public void Validate_WithoutPassword_ShouldFailOnPassword()
    {
        var result = _sut.Validate(new RegisterUserCommand(Email, "", DisplayName));

        result.Errors.Should().ContainSingle().Which.PropertyName.Should().Be(nameof(RegisterUserCommand.Password));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(" a ")]
    public void Validate_WithMissingOrTooShortDisplayName_ShouldFailOnceOnDisplayName(string displayName)
    {
        var result = _sut.Validate(new RegisterUserCommand(Email, Password, displayName));

        result.Errors.Should().ContainSingle()
            .Which.PropertyName.Should().Be(nameof(RegisterUserCommand.DisplayName));
    }

    [Fact]
    public void Validate_WithTooLongDisplayName_ShouldFailOnDisplayName()
    {
        var result = _sut.Validate(new RegisterUserCommand(Email, Password, new string('a', 51)));

        result.Errors.Should().ContainSingle()
            .Which.PropertyName.Should().Be(nameof(RegisterUserCommand.DisplayName));
    }
}
