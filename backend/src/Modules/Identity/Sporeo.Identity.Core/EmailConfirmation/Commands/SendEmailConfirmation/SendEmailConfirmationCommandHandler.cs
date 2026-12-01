// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Identity.Core.Email;
using Sporeo.Identity.Core.Email.Abstractions;
using Sporeo.Identity.Core.Email.Model;
using Sporeo.Identity.Core.EmailConfirmation.Abstractions;
using Sporeo.Identity.Core.EmailConfirmation.Emails;

namespace Sporeo.Identity.Core.EmailConfirmation.Commands.SendEmailConfirmation;

// The token is created here, when the e-mail is sent, and never travels in the registration event.
// A failed delivery is not caught: the consumer retries the event, and then dead-letters it.
internal sealed class SendEmailConfirmationCommandHandler(
    IEmailConfirmationService emailConfirmationService,
    IEmailSender emailSender,
    FrontendLinks frontendLinks) : ICommandHandler<SendEmailConfirmationCommand>
{
    public async Task<Result> Handle(SendEmailConfirmationCommand request, CancellationToken cancellationToken)
    {
        var ticket = await emailConfirmationService.CreateTokenAsync(request.UserId, cancellationToken);
        if (ticket is null)
        {
            // Deleted meanwhile, or created confirmed (the development seed, --create-admin).
            return Result.Success();
        }

        await emailSender.SendAsync(
            EmailConfirmationEmail.Create(
                new EmailRecipient(ticket.UserId, ticket.Email),
                frontendLinks.EmailConfirmation(ticket.UserId, ticket.Token),
                ticket.ExpiresAfter),
            cancellationToken);

        return Result.Success();
    }
}
