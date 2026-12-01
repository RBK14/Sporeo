// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using MassTransit;
using MediatR;
using Sporeo.Identity.Core.Profiles.Commands.DeleteUserProfile;
using Sporeo.Identity.Messaging.Contracts.Events;

namespace Sporeo.Identity.Infrastructure.Profiles.Messaging;

/// <summary>
/// Deletes the profile of a deleted account through <see cref="DeleteUserProfileCommand"/>.
/// </summary>
/// <remarks>
/// <para>
/// A thin adapter: the command is idempotent, so it needs no inbox, and a redelivered event or an account without
/// a profile changes nothing. A database failure throws, so the shared retry policy runs and the event ends in the
/// <c>_error</c> queue once the retries are exhausted.
/// </para>
/// <para>
/// The command never fails today; a failed result still throws, so it is retried and dead-lettered rather than lost.
/// </para>
/// </remarks>
// TODO: The registration and deletion events travel through separate queues, so their order is not guaranteed.
// When the profile creation waits in a redelivery or in the _error queue while the account is deleted, this consumer
// finds nothing, and the late registration event then creates an orphaned profile. Accepted for now; the fix is
// a tombstone of deleted profiles that the creation checks.
internal sealed class UserDeletedConsumer(ISender sender) : IConsumer<UserDeletedIntegrationEvent>
{
    public async Task Consume(ConsumeContext<UserDeletedIntegrationEvent> context)
    {
        var message = context.Message;

        var result = await sender.Send(new DeleteUserProfileCommand(message.UserId), context.CancellationToken);

        if (result.IsFailure)
        {
            throw new InvalidOperationException(
                $"Deleting the profile of user {message.UserId} failed: {result.Error.Code}.");
        }
    }
}
