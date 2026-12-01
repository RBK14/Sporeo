// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;

namespace Sporeo.Identity.Core.Passwords.Commands.ResetPassword;

/// <summary>
/// Command that sets a new password with the token from a password reset link and signs the account out of every device.
/// </summary>
/// <param name="UserId">The account identifier from the link.</param>
/// <param name="Token">The token from the link.</param>
/// <param name="NewPassword">The new password; its rules are checked by the account store.</param>
public sealed record ResetPasswordCommand(Guid UserId, string Token, string NewPassword) : ICommand;
