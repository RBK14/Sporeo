// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;

namespace Sporeo.Identity.Core.EmailConfirmation.Commands.ResendEmailConfirmation;

/// <summary>
/// Command that e-mails a new e-mail confirmation link to the account that uses the address. It succeeds whether such
/// an unconfirmed account exists or not, so the caller cannot tell.
/// </summary>
/// <param name="Email">The e-mail address of the account.</param>
public sealed record ResendEmailConfirmationCommand(string Email) : ICommand;
