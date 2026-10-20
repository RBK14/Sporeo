using MassTransit;
using Microsoft.Extensions.Logging;
using Sporeo.Identity.Core.Profiles.Abstractions;
using Sporeo.Identity.Core.Profiles.Model;
using Sporeo.Identity.Messaging.Contracts.Events;

namespace Sporeo.Identity.Infrastructure.Profiles.Messaging;

/// <summary>
/// Creates the profile of a newly registered account.
/// </summary>
/// <remarks>
/// <para>
/// Idempotent by the profile key, so it needs no inbox: a redelivered event finds the profile and changes nothing.
/// A database failure throws, so the shared retry policy runs and the event ends in the <c>_error</c> queue once the
/// retries are exhausted.
/// </para>
/// <para>
/// It calls the store directly rather than through MediatR: the bus, consumers included, is registered also by
/// <c>--migrate</c>, which has no MediatR.
/// </para>
/// </remarks>
internal sealed class UserRegisteredConsumer(
    IUserProfileStore profileStore,
    ILogger<UserRegisteredConsumer> logger) : IConsumer<UserRegisteredIntegrationEvent>
{
    public async Task Consume(ConsumeContext<UserRegisteredIntegrationEvent> context)
    {
        var message = context.Message;

        var created = await profileStore.TryCreateAsync(
            new UserProfile
            {
                UserId = message.UserId,
                DisplayName = message.DisplayName,
                CreatedAt = message.RegisteredAt,
                UpdatedAt = message.RegisteredAt
            },
            context.CancellationToken);

        if (created)
        {
            logger.LogInformation("Created the profile of user {UserId}.", message.UserId);
        }
        else
        {
            logger.LogDebug("The profile of user {UserId} already exists; the event was a duplicate.", message.UserId);
        }
    }
}
