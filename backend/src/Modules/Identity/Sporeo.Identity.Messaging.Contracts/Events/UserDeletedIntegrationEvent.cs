// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Identity.Messaging.Contracts.Events;

/// <summary>
/// Published when an account is deleted for good. Every service that keeps data tied to the <see cref="UserId"/>
/// consumes it and deletes that data.
/// </summary>
/// <remarks>
/// <para>
/// Part of the contract between services: the namespace and the type name form the message type on the broker,
/// so renaming or moving this type breaks consumers that are already deployed. Add members only; never remove or
/// rename them. Never add personal data: the account is gone, and the event outlives it in queues and logs.
/// </para>
/// <para>
/// The message identifier is not the <see cref="UserId"/>, which already identifies
/// <see cref="UserRegisteredIntegrationEvent"/>: an inbox that deduplicates by message and consumer would take this
/// event for a duplicate in a consumer that handles both. A redelivery from the outbox keeps the same identifier.
/// </para>
/// </remarks>
/// <param name="UserId">The identifier of the deleted account, also the <c>sub</c> claim of its tokens.</param>
/// <param name="DeletedAt">When the account was deleted.</param>
public sealed record UserDeletedIntegrationEvent(Guid UserId, DateTimeOffset DeletedAt);
