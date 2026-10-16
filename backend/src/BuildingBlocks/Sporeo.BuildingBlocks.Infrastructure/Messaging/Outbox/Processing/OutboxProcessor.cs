using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Sporeo.BuildingBlocks.Application.Messaging.DomainEvents;
using Sporeo.BuildingBlocks.Domain.Events;
using Sporeo.BuildingBlocks.Domain.Time;
using Sporeo.BuildingBlocks.Infrastructure.Messaging.Outbox.Abstractions;
using Sporeo.BuildingBlocks.Infrastructure.Messaging.Outbox.Configuration;
using Sporeo.BuildingBlocks.Infrastructure.Messaging.Outbox.Models;
using Sporeo.BuildingBlocks.Infrastructure.Messaging.Outbox.Serialization;

namespace Sporeo.BuildingBlocks.Infrastructure.Messaging.Outbox.Processing;

/// <summary>
/// Processes pending outbox messages with retry and dead-letter handling.
/// </summary>
public sealed class OutboxProcessor(
    IOutboxStore outboxStore,
    IDomainEventTypeRegistry eventTypeRegistry,
    IOutboxMessageDispatcher dispatcher,
    IOptions<OutboxOptions> options,
    ILogger<OutboxProcessor> logger) : IOutboxProcessor
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new TypedIdJsonConverterFactory() }
    };

    /// <inheritdoc />
    public async Task<OutboxProcessingResult> ProcessOutboxMessagesAsync(CancellationToken cancellationToken = default)
    {
        var now = SystemTimeProvider.Now;
        var batchSize = options.Value.BatchSize;
        var maxRetries = options.Value.MaxRetries;
        var messages = await outboxStore.GetUnprocessedMessagesAsync(batchSize, cancellationToken);

        if (messages.Count == 0)
            return new OutboxProcessingResult(0, 0, 0, 0);

        logger.LogInformation("Processing {Count} outbox events.", messages.Count);

        var processed = 0;
        var deadLettered = 0;
        var retried = 0;
        var deferred = 0;

        for (var index = 0; index < messages.Count; index++)
        {
            var message = messages[index];

            try
            {
                if (!eventTypeRegistry.TryResolve(message.Type, out var eventType))
                    throw new InvalidOperationException($"Event type '{message.Type}' is not registered.");

                var domainEvent = JsonSerializer.Deserialize(message.Content, eventType, JsonOptions) as IDomainEvent
                    ?? throw new InvalidOperationException($"Event {message.Id} is null after deserialization.");

                await dispatcher.DispatchAsync(domainEvent, eventType, cancellationToken);
                message.MarkAsProcessed(SystemTimeProvider.Now);
                processed++;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "An error occurred while processing outbox event {EventId}.", message.Id);

                if (message.RetryCount + 1 >= maxRetries)
                {
                    logger.LogCritical("Outbox event {EventId} moved to dead-letter.", message.Id);
                    message.MarkAsDeadLetter(ex.Message);
                    deadLettered++;
                }
                else
                {
                    var backoffMinutes = Math.Pow(2, message.RetryCount);
                    message.MarkAsFailed(ex.Message, now.AddMinutes(backoffMinutes));
                    retried++;
                }

                // The failing event spends a retry like any other failure, so a long outage still dead-letters it.
                // The rest of the batch would fail the same way, so it goes back untouched, keeping its retry budget.
                if (TryGetBatchDeferral(ex, out var dependency, out var retryAfter))
                {
                    var remaining = messages.Skip(index + 1).ToList();
                    var nextAttempt = now.Add(retryAfter ?? options.Value.DependencyUnavailableDeferral);

                    foreach (var pending in remaining)
                        pending.Defer(nextAttempt, $"Deferred: {dependency} unavailable.");

                    deferred = remaining.Count;

                    logger.LogWarning(
                        "{Dependency} is unavailable. Halting the batch and deferring {Count} outbox events until {NextAttempt}.",
                        dependency,
                        deferred,
                        nextAttempt);
                    break;
                }
            }
        }

        await outboxStore.CommitChangesAsync(cancellationToken);
        return new OutboxProcessingResult(processed, deadLettered, retried, deferred);
    }

    private static bool TryGetBatchDeferral(Exception exception, out string dependency, out TimeSpan? retryAfter)
    {
        switch (exception)
        {
            case DependencyUnavailableException unavailable:
                dependency = unavailable.Dependency;
                retryAfter = unavailable.RetryAfter;
                return true;
            case HttpRequestException { StatusCode: System.Net.HttpStatusCode.TooManyRequests }:
                dependency = "Rate-limited upstream service";
                retryAfter = null;
                return true;
            default:
                dependency = string.Empty;
                retryAfter = null;
                return false;
        }
    }
}
