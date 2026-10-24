using FluentValidation;

namespace Sporeo.Identity.Core.Passwords.Commands.ResetPassword;

/// <summary>
/// Validates the shape of <see cref="ResetPasswordCommand"/>. The token and the password rules are checked by the
/// account store.
/// </summary>
internal sealed class ResetPasswordCommandValidator : AbstractValidator<ResetPasswordCommand>
{
    public ResetPasswordCommandValidator()
    {
        RuleFor(command => command.UserId).NotEmpty();
        RuleFor(command => command.Token).NotEmpty();
        RuleFor(command => command.NewPassword).NotEmpty();
    }
}
