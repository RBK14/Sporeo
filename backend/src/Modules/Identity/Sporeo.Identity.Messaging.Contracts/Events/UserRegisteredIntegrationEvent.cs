// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Identity.Messaging.Contracts.Events;

/// <summary>
/// Published when an account is created: by sign-up, by the development seed or by the administrator CLI.
/// </summary>
/// <remarks>
/// <para>
/// Part of the contract between services: the namespace and the type name form the message type on the broker,
/// so renaming or moving this type breaks consumers that are already deployed. Add members only; never remove or
/// rename them.
/// </para>
/// <para>
/// The message identifier equals <see cref="UserId"/>, so a consumer recognizes a redelivered event as a duplicate.
/// The event carries the e-mail address, which is personal data: messages left in <c>_error</c> queues must be
/// cleared periodically.
/// </para>
/// </remarks>
/// <param name="UserId">The identifier of the new account, also the <c>sub</c> claim of its tokens.</param>
/// <param name="Email">The e-mail address of the account.</param>
/// <param name="DisplayName">The name the user chose to be shown under; it belongs to the profile, not the account.</param>
/// <param name="RegisteredAt">When the account was created.</param>
public sealed record UserRegisteredIntegrationEvent(
    Guid UserId,
    string Email,
    string DisplayName,
    DateTimeOffset RegisteredAt);
