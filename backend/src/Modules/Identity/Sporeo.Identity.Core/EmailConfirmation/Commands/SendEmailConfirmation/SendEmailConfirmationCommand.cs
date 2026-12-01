// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;

namespace Sporeo.Identity.Core.EmailConfirmation.Commands.SendEmailConfirmation;

/// <summary>
/// Command that e-mails an e-mail confirmation link to a newly registered account. It does nothing when the account
/// no longer exists or its address is confirmed already.
/// </summary>
/// <remarks>
/// A failed delivery throws <see cref="Email.EmailDeliveryException"/> rather than failing the result, so the
/// consumer of the registration event that sends this command retries it.
/// </remarks>
/// <param name="UserId">The account identifier.</param>
public sealed record SendEmailConfirmationCommand(Guid UserId) : ICommand;
