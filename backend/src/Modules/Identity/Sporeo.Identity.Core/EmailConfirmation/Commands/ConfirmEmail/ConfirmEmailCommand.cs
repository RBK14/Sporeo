// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;

namespace Sporeo.Identity.Core.EmailConfirmation.Commands.ConfirmEmail;

/// <summary>
/// Command that confirms the e-mail address of an account with the token from an e-mail confirmation link.
/// </summary>
/// <param name="UserId">The account identifier from the link.</param>
/// <param name="Token">The token from the link.</param>
public sealed record ConfirmEmailCommand(Guid UserId, string Token) : ICommand;
