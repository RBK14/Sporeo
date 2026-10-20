using FluentValidation;

namespace Sporeo.Identity.Core.Profiles.Commands.UpdateUserProfile;

/// <summary>
/// Validates <see cref="UpdateUserProfileCommand"/>.
/// </summary>
internal sealed class UpdateUserProfileCommandValidator : AbstractValidator<UpdateUserProfileCommand>
{
    public UpdateUserProfileCommandValidator()
    {
        RuleFor(command => command.DisplayName).NotEmpty();

        // The handler stores the trimmed name, so the length rule counts it the same way.
        // A separate rule: When would otherwise switch NotEmpty off as well.
        RuleFor(command => command.DisplayName)
            .Must(name => name.Trim().Length is >= UserProfileRules.DisplayNameMinLength and <= UserProfileRules.DisplayNameMaxLength)
            .When(command => !string.IsNullOrWhiteSpace(command.DisplayName))
            .WithMessage(
                $"'Display Name' must be between {UserProfileRules.DisplayNameMinLength} and {UserProfileRules.DisplayNameMaxLength} characters long.");
    }
}
