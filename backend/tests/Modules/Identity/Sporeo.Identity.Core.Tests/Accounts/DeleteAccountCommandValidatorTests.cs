using FluentAssertions;
using Sporeo.Identity.Core.Accounts.Commands.DeleteAccount;

namespace Sporeo.Identity.Core.Tests.Accounts;

public sealed class DeleteAccountCommandValidatorTests
{
    private readonly DeleteAccountCommandValidator _validator = new();

    [Fact]
    public void Validate_WithAllValues_ShouldPass()
    {
        _validator.Validate(new DeleteAccountCommand(Guid.NewGuid(), "Player123")).IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_WithMissingValues_ShouldFailOnEachField()
    {
        var result = _validator.Validate(new DeleteAccountCommand(Guid.Empty, ""));

        result.Errors.Select(error => error.PropertyName).Should().BeEquivalentTo(
            nameof(DeleteAccountCommand.UserId),
            nameof(DeleteAccountCommand.Password));
    }
}
