// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using MassTransit;
using MediatR;
using Sporeo.Identity.Core.EmailConfirmation.Commands.SendEmailConfirmation;
using Sporeo.Identity.Messaging.Contracts.Events;

namespace Sporeo.Identity.Infrastructure.Accounts.Messaging;

/// <summary>
/// E-mails the confirmation link to a newly registered account through <see cref="SendEmailConfirmationCommand"/>.
/// </summary>
/// <remarks>
/// <para>
/// A thin adapter: the command creates the token only now, so the token never travels in the event. A failed delivery
/// throws, so the shared retry policy runs and the event ends in the <c>_error</c> queue once the retries are
/// exhausted; sign-up itself never waits for the mail server.
/// </para>
/// <para>
/// No inbox: the consumer writes nothing, and an event delivered again after the e-mail went out only sends another
/// valid link. It stays in Identity when the profiles move to a users service, as it works on the account.
/// </para>
/// </remarks>
internal sealed class EmailConfirmationConsumer(ISender sender) : IConsumer<UserRegisteredIntegrationEvent>
{
    public async Task Consume(ConsumeContext<UserRegisteredIntegrationEvent> context)
    {
        var message = context.Message;

        var result = await sender.Send(new SendEmailConfirmationCommand(message.UserId), context.CancellationToken);

        if (result.IsFailure)
        {
            throw new InvalidOperationException(
                $"Sending the e-mail confirmation of user {message.UserId} failed: {result.Error.Code}.");
        }
    }
}
