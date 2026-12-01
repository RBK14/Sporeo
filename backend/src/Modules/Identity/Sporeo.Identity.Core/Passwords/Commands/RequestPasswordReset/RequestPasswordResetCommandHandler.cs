// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Identity.Core.Email;
using Sporeo.Identity.Core.Email.Abstractions;
using Sporeo.Identity.Core.Email.Model;
using Sporeo.Identity.Core.Passwords.Abstractions;
using Sporeo.Identity.Core.Passwords.Emails;

namespace Sporeo.Identity.Core.Passwords.Commands.RequestPasswordReset;

// The e-mail is sent while the request waits rather than through the outbox: the token must never be saved in the
// outbox table or carried by the broker. The result is the same whether the address has an account or the delivery
// fails, so the response tells nothing about either.
internal sealed class RequestPasswordResetCommandHandler(
    IPasswordResetService passwordResetService,
    IEmailSender emailSender,
    FrontendLinks frontendLinks) : ICommandHandler<RequestPasswordResetCommand>
{
    public async Task<Result> Handle(RequestPasswordResetCommand request, CancellationToken cancellationToken)
    {
        var ticket = await passwordResetService.CreateTokenAsync(request.Email.Trim(), cancellationToken);
        if (ticket is null)
        {
            // Nothing to log: the address is personal data, and there is no user id to name.
            return Result.Success();
        }

        var message = PasswordResetEmail.Create(
            new EmailRecipient(ticket.UserId, ticket.Email),
            frontendLinks.PasswordReset(ticket.UserId, ticket.Token),
            ticket.ExpiresAfter);

        // A failed delivery is logged by the sender and changes nothing in the response.
        await emailSender.TrySendAsync(message, cancellationToken);

        return Result.Success();
    }
}
