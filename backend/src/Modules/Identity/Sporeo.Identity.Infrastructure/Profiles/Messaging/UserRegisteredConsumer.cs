// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using MassTransit;
using MediatR;
using Sporeo.Identity.Core.Profiles.Commands.CreateUserProfile;
using Sporeo.Identity.Messaging.Contracts.Events;

namespace Sporeo.Identity.Infrastructure.Profiles.Messaging;

/// <summary>
/// Creates the profile of a newly registered account through <see cref="CreateUserProfileCommand"/>.
/// </summary>
/// <remarks>
/// <para>
/// A thin adapter: the command normalizes the display name and is idempotent by the profile key, so it needs no inbox
/// and a redelivered event changes nothing. A database failure throws, so the shared retry policy runs and the event
/// ends in the <c>_error</c> queue once the retries are exhausted.
/// </para>
/// <para>
/// The command never fails today; a failed result still throws, so it is retried and dead-lettered rather than lost.
/// </para>
/// </remarks>
internal sealed class UserRegisteredConsumer(ISender sender) : IConsumer<UserRegisteredIntegrationEvent>
{
    public async Task Consume(ConsumeContext<UserRegisteredIntegrationEvent> context)
    {
        var message = context.Message;

        var result = await sender.Send(
            new CreateUserProfileCommand(message.UserId, message.DisplayName, message.RegisteredAt),
            context.CancellationToken);

        if (result.IsFailure)
        {
            throw new InvalidOperationException(
                $"Creating the profile of user {message.UserId} failed: {result.Error.Code}.");
        }
    }
}
