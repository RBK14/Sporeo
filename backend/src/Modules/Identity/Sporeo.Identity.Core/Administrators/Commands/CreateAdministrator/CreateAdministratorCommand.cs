// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.Identity.Core.Administrators.Model;

namespace Sporeo.Identity.Core.Administrators.Commands.CreateAdministrator;

/// <summary>
/// Command that creates an administrator account without a password and e-mails it the link that sets one.
/// Only the administrator CLI sends it.
/// </summary>
/// <param name="Email">The e-mail address of the new account.</param>
/// <param name="DisplayName">The name shown to other users, carried by the registration event to the profile.</param>
public sealed record CreateAdministratorCommand(string Email, string DisplayName) : ICommand<CreatedAdministrator>;
