using FluentValidation;

namespace Sporeo.Identity.Core.Profiles.Commands.UpdateUserProfile;

/// <summary>
/// Validates <see cref="UpdateUserProfileCommand"/>.
/// </summary>
internal sealed class UpdateUserProfileCommandValidator : AbstractValidator<UpdateUserProfileCommand>
{
    public UpdateUserProfileCommandValidator()
    {
        // The handler stores the trimmed name, so the length rule counts it the same way.
        RuleFor(command => command.DisplayName).ProfileDisplayName();
    }
}
