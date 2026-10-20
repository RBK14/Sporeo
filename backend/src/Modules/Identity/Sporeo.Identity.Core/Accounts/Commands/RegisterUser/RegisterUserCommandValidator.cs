using FluentValidation;

namespace Sporeo.Identity.Core.Accounts.Commands.RegisterUser;

/// <summary>
/// Validates the shape of <see cref="RegisterUserCommand"/>. The password rules are checked by the account store,
/// which reports each broken rule as an error of the <c>Password</c> field.
/// </summary>
internal sealed class RegisterUserCommandValidator : AbstractValidator<RegisterUserCommand>
{
    public RegisterUserCommandValidator()
    {
        // The handler stores the trimmed address, so the rules check it the same way.
        // The rule reads a computed value, so it names the field itself; errors stay under Email.
        RuleFor(command => command.Email == null ? null : command.Email.Trim())
            .NotEmpty()
            .MaximumLength(AccountRules.EmailMaxLength)
            .EmailAddress()
            .OverridePropertyName(nameof(RegisterUserCommand.Email));

        RuleFor(command => command.Password).NotEmpty();

        RuleFor(command => command.DisplayName).NotEmpty();

        // The handler stores the trimmed name, so the length rule counts it the same way.
        // A separate rule: When would otherwise switch NotEmpty off as well.
        RuleFor(command => command.DisplayName)
            .Must(name => name.Trim().Length is >= AccountRules.DisplayNameMinLength and <= AccountRules.DisplayNameMaxLength)
            .When(command => !string.IsNullOrWhiteSpace(command.DisplayName))
            .WithMessage(
                $"'Display Name' must be between {AccountRules.DisplayNameMinLength} and {AccountRules.DisplayNameMaxLength} characters long.");
    }
}
