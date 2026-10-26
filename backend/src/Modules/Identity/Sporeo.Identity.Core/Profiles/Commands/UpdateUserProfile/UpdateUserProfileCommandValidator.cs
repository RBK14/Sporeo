using FluentValidation;
using Sporeo.BuildingBlocks.Application.Validation;
using Sporeo.Identity.Core.Common;

namespace Sporeo.Identity.Core.Profiles.Commands.UpdateUserProfile;

/// <summary>
/// Validates <see cref="UpdateUserProfileCommand"/>.
/// </summary>
internal sealed class UpdateUserProfileCommandValidator : AbstractValidator<UpdateUserProfileCommand>
{
    public UpdateUserProfileCommandValidator()
    {
        RuleFor(command => command.DisplayName).NotEmpty().WithError(Errors.Profile.DisplayNameRequired);

        // The handler stores the trimmed name, so the length rule counts it the same way.
        // A separate rule: When would otherwise switch NotEmpty off as well.
        RuleFor(command => command.DisplayName)
            .Must(name => name.Trim().Length is >= UserProfileRules.DisplayNameMinLength and <= UserProfileRules.DisplayNameMaxLength)
            .When(command => !string.IsNullOrWhiteSpace(command.DisplayName))
            .WithError(Errors.Profile.InvalidDisplayNameLength);
    }
}
