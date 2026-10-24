using FluentValidation;
using Sporeo.Identity.Core.Accounts;

namespace Sporeo.Identity.Core.Administrators.Commands.CreateAdministrator;

/// <summary>
/// Validates the shape of <see cref="CreateAdministratorCommand"/> with the same rules as sign-up.
/// </summary>
internal sealed class CreateAdministratorCommandValidator : AbstractValidator<CreateAdministratorCommand>
{
    public CreateAdministratorCommandValidator()
    {
        // The handler stores the trimmed address, so the rules check it the same way.
        RuleFor(command => command.Email == null ? null : command.Email.Trim())
            .NotEmpty()
            .MaximumLength(AccountRules.EmailMaxLength)
            .EmailAddress()
            .OverridePropertyName(nameof(CreateAdministratorCommand.Email));

        RuleFor(command => command.DisplayName).NotEmpty();

        // A separate rule: When would otherwise switch NotEmpty off as well.
        RuleFor(command => command.DisplayName)
            .Must(name => name.Trim().Length is >= AccountRules.DisplayNameMinLength and <= AccountRules.DisplayNameMaxLength)
            .When(command => !string.IsNullOrWhiteSpace(command.DisplayName))
            .WithMessage(
                $"'Display Name' must be between {AccountRules.DisplayNameMinLength} and {AccountRules.DisplayNameMaxLength} characters long.");
    }
}
