using MassTransit;
using Microsoft.Extensions.Logging;
using Sporeo.Identity.Core.Profiles;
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
/// It does not trust the display name of the event: <see cref="UserProfileDisplayName"/> brings it within the profile
/// rules, so the profile is always created and bad data never sends the event to the <c>_error</c> queue.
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

        var displayName = UserProfileDisplayName.Normalize(message.DisplayName, message.UserId);
        if (displayName != message.DisplayName?.Trim())
        {
            logger.LogWarning(
                "The display name of user {UserId} broke the profile rules and was replaced or shortened.",
                message.UserId);
        }

        var created = await profileStore.TryCreateAsync(
            new UserProfile
            {
                UserId = message.UserId,
                DisplayName = displayName,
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
