// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;

namespace Sporeo.Identity.Core.Passwords.Commands.RequestPasswordReset;

/// <summary>
/// Command that e-mails a password reset link to the account that uses the address. It succeeds whether such an
/// account exists or not, so the caller cannot tell.
/// </summary>
/// <param name="Email">The e-mail address of the account.</param>
public sealed record RequestPasswordResetCommand(string Email) : ICommand;
