using FluentValidation;

namespace Sporeo.Identity.Core.EmailConfirmation.Commands.ConfirmEmail;

/// <summary>
/// Validates the shape of <see cref="ConfirmEmailCommand"/>. The token itself is checked by the account store.
/// </summary>
internal sealed class ConfirmEmailCommandValidator : AbstractValidator<ConfirmEmailCommand>
{
    public ConfirmEmailCommandValidator()
    {
        RuleFor(command => command.UserId).NotEmpty();
        RuleFor(command => command.Token).NotEmpty();
    }
}
