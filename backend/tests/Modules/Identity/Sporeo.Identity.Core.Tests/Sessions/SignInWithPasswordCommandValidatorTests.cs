using FluentAssertions;
using Sporeo.Identity.Core.Sessions;
using Sporeo.Identity.Core.Sessions.Commands.SignInWithPassword;

namespace Sporeo.Identity.Core.Tests.Sessions;

public sealed class SignInWithPasswordCommandValidatorTests
{
    private readonly SignInWithPasswordCommandValidator _sut = new();

    [Fact]
    public void Validate_WithCredentials_ShouldPass()
    {
        _sut.Validate(new SignInWithPasswordCommand("user@sporeo.local", "secret", SignInClients.Web))
            .IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData("", "secret", nameof(SignInWithPasswordCommand.Email))]
    [InlineData("user@sporeo.local", "", nameof(SignInWithPasswordCommand.Password))]
    public void Validate_WithMissingCredential_ShouldFailOnThatField(string email, string password, string field)
    {
        var result = _sut.Validate(new SignInWithPasswordCommand(email, password, SignInClients.Web));

        result.Errors.Should().ContainSingle().Which.PropertyName.Should().Be(field);
    }
}
