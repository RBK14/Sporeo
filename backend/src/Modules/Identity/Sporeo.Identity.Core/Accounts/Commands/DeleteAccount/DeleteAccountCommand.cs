// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;

namespace Sporeo.Identity.Core.Accounts.Commands.DeleteAccount;

/// <summary>
/// Command that deletes the account of the signed-in user for good, confirmed with its current password.
/// Succeeds without a change when the account is gone already.
/// </summary>
/// <param name="UserId">The account to delete, always the signed-in user.</param>
/// <param name="Password">The current password of the account.</param>
public sealed record DeleteAccountCommand(Guid UserId, string Password) : ICommand;
