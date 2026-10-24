using Microsoft.Extensions.Logging;
using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Identity.Core.Accounts.Abstractions;
using Sporeo.Identity.Core.Accounts.Emails;
using Sporeo.Identity.Core.Email;
using Sporeo.Identity.Core.Email.Abstractions;
using Sporeo.Identity.Core.Email.Model;

namespace Sporeo.Identity.Core.Accounts.Commands.DeleteAccount;

internal sealed class DeleteAccountCommandHandler(
    IAccountDeletionService accountDeletionService,
    IEmailSender emailSender,
    ILogger<DeleteAccountCommandHandler> logger) : ICommandHandler<DeleteAccountCommand>
{
    public async Task<Result> Handle(DeleteAccountCommand request, CancellationToken cancellationToken)
    {
        var verified = await accountDeletionService.VerifyPasswordAsync(
            request.UserId,
            request.Password,
            cancellationToken);
        if (verified.IsFailure)
        {
            return Result.Failure(verified.Error);
        }

        // The address is kept in memory for the notice, because the account and its address are gone after the delete.
        var account = verified.Value;
        if (account is null)
        {
            // A repeated request, or an access token that outlived its account: what the user asked for is done.
            logger.LogDebug("The account of user {UserId} was deleted already.", request.UserId);
            return Result.Success();
        }

        var deleted = await accountDeletionService.DeleteAsync(request.UserId, cancellationToken);
        if (deleted.IsFailure)
        {
            return Result.Failure(deleted.Error);
        }

        if (!deleted.Value)
        {
            // A parallel request deleted the account between the password check and the delete, and sends the notice.
            return Result.Success();
        }

        try
        {
            await emailSender.SendAsync(
                AccountDeletedEmail.Create(new EmailRecipient(account.Id, account.Email)),
                cancellationToken);
        }
        catch (EmailDeliveryException exception)
        {
            // The account is deleted either way; the notice is a courtesy.
            logger.LogWarning(exception, "The account deleted e-mail to user {UserId} was not sent.", request.UserId);
        }

        return Result.Success();
    }
}
