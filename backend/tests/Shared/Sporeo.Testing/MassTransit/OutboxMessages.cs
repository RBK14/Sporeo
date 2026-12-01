// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Text.Json;
using MassTransit;
using MassTransit.EntityFrameworkCoreIntegration;
using Microsoft.EntityFrameworkCore;

namespace Sporeo.Testing.MassTransit;

/// <summary>
/// Reads the integration messages that wait in a MassTransit Entity Framework outbox, so tests can check what a
/// service is about to publish without a running bus.
/// </summary>
public static class OutboxMessages
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    /// <summary>
    /// Reads the outbox messages of type <typeparamref name="TMessage"/>, optionally only the one with the identifier.
    /// </summary>
    /// <typeparam name="TMessage">The message contract to read.</typeparam>
    /// <param name="dbContext">The DbContext that maps the outbox entities.</param>
    /// <param name="messageId">The message identifier to look for, or <see langword="null"/> for all messages of the type.</param>
    /// <param name="jsonOptions">
    /// The settings to read the messages with, for example with the converters of the event bus; web defaults otherwise.
    /// </param>
    /// <returns>The deserialized messages.</returns>
    public static async Task<IReadOnlyList<TMessage>> ReadAsync<TMessage>(
        DbContext dbContext,
        Guid? messageId = null,
        JsonSerializerOptions? jsonOptions = null)
        where TMessage : class
    {
        var query = dbContext.Set<OutboxMessage>().AsNoTracking();
        if (messageId is not null)
        {
            query = query.Where(message => message.MessageId == messageId);
        }

        var messageType = MessageUrn.ForTypeString<TMessage>();
        var messages = await query.ToListAsync();

        return messages
            .Where(message => message.MessageType.Contains(messageType, StringComparison.Ordinal))
            .Select(message => JsonSerializer.Deserialize<Envelope<TMessage>>(message.Body, jsonOptions ?? JsonOptions)!.Message)
            .ToList();
    }

    // The outbox stores the serialized MassTransit envelope; the contract itself is its "message".
    private sealed record Envelope<TMessage>(TMessage Message);
}
