using Microsoft.Extensions.Logging;
using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Identity.Core.Accounts;
using Sporeo.Identity.Core.Accounts.Abstractions;
using Sporeo.Identity.Core.Accounts.Model;
using Sporeo.Identity.Core.Administrators.Emails;
using Sporeo.Identity.Core.Administrators.Model;
using Sporeo.Identity.Core.Email;
using Sporeo.Identity.Core.Email.Abstractions;
using Sporeo.Identity.Core.Email.Model;
using Sporeo.Identity.Core.Passwords.Abstractions;

namespace Sporeo.Identity.Core.Administrators.Commands.CreateAdministrator;

// The password is never chosen by whoever runs the CLI: the account has none until its owner follows the link,
// which is a password reset link, so the reset page sets it. The link goes to the mailbox, which proves the address.
internal sealed class CreateAdministratorCommandHandler(
    IAccountService accountService,
    IPasswordResetService passwordResetService,
    IEmailSender emailSender,
    FrontendLinks frontendLinks,
    ILogger<CreateAdministratorCommandHandler> logger) : ICommandHandler<CreateAdministratorCommand, CreatedAdministrator>
{
    public async Task<Result<CreatedAdministrator>> Handle(
        CreateAdministratorCommand request,
        CancellationToken cancellationToken)
    {
        var email = request.Email.Trim();

        // The User role too, so revoking Admin later leaves an ordinary account.
        var created = await accountService.CreateAsync(
            new NewAccount(email, Password: null, [Roles.Admin, Roles.User], EmailConfirmed: true, request.DisplayName.Trim()),
            cancellationToken);
        if (created.IsFailure)
        {
            return Result.Failure<CreatedAdministrator>(created.Error);
        }

        var userId = created.Value;
        var ticket = await passwordResetService.CreateTokenAsync(email, cancellationToken)
            ?? throw new InvalidOperationException(
                $"No password reset token was issued for the administrator account {userId} that was just created.");

        try
        {
            await emailSender.SendAsync(
                AdministratorInvitationEmail.Create(
                    new EmailRecipient(userId, ticket.Email),
                    frontendLinks.PasswordReset(userId, ticket.Token),
                    ticket.ExpiresAfter),
                cancellationToken);
        }
        catch (EmailDeliveryException exception)
        {
            // The account exists, so this is no failure that left everything unchanged; the caller tells the operator.
            logger.LogWarning(exception, "The administrator invitation e-mail to user {UserId} was not sent.", userId);
            return new CreatedAdministrator(userId, InvitationSent: false);
        }

        return new CreatedAdministrator(userId, InvitationSent: true);
    }
}
