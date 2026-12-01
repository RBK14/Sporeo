// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;

namespace Sporeo.Identity.Core.Accounts.Commands.RegisterUser;

/// <summary>
/// Command that creates an account with the <see cref="Roles.User"/> role on sign-up.
/// </summary>
/// <param name="Email">The e-mail address, which is also the sign-in name.</param>
/// <param name="Password">The password; its rules are checked by the account store.</param>
/// <param name="DisplayName">The name shown to other users.</param>
public sealed record RegisterUserCommand(string Email, string Password, string DisplayName) : ICommand<Guid>;
