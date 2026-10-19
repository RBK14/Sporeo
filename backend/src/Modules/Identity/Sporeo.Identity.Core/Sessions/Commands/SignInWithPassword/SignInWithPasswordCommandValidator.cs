using FluentValidation;

namespace Sporeo.Identity.Core.Sessions.Commands.SignInWithPassword;

/// <summary>
/// Validates that <see cref="SignInWithPasswordCommand"/> carries the credentials.
/// The password rules are not checked here: an account may still have a password set under older rules.
/// </summary>
internal sealed class SignInWithPasswordCommandValidator : AbstractValidator<SignInWithPasswordCommand>
{
    public SignInWithPasswordCommandValidator()
    {
        RuleFor(command => command.Email).NotEmpty();
        RuleFor(command => command.Password).NotEmpty();
    }
}
