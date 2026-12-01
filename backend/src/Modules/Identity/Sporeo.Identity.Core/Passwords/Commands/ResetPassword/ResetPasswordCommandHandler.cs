// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Identity.Core.Email.Abstractions;
using Sporeo.Identity.Core.Email.Model;
using Sporeo.Identity.Core.Passwords.Abstractions;
using Sporeo.Identity.Core.Passwords.Emails;
using Sporeo.Identity.Core.Sessions.Abstractions;

namespace Sporeo.Identity.Core.Passwords.Commands.ResetPassword;

internal sealed class ResetPasswordCommandHandler(
    IPasswordResetService passwordResetService,
    ISessionRevoker sessionRevoker,
    IEmailSender emailSender) : ICommandHandler<ResetPasswordCommand>
{
    public async Task<Result> Handle(ResetPasswordCommand request, CancellationToken cancellationToken)
    {
        var reset = await passwordResetService.ResetPasswordAsync(
            request.UserId,
            request.Token,
            request.NewPassword,
            cancellationToken);
        if (reset.IsFailure)
        {
            return Result.Failure(reset.Error);
        }

        // The reset has changed the security stamp already, so no refresh token issued before it works again.
        // Revoking also ends the sessions whose refresh token is never used again and leaves no stale entries.
        await sessionRevoker.RevokeAllAsync(request.UserId, cancellationToken);

        // The password is changed either way; the notice is a courtesy.
        await emailSender.TrySendAsync(
            PasswordChangedEmail.Create(new EmailRecipient(reset.Value.Id, reset.Value.Email)),
            cancellationToken);

        return Result.Success();
    }
}
