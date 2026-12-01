// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.Identity.Core.Administrators.Model;

namespace Sporeo.Identity.Core.Administrators.Commands.GrantAdministrator;

/// <summary>
/// Command that grants the <c>Admin</c> role to an existing account. Only the administrator CLI sends it.
/// </summary>
/// <param name="Email">The e-mail address of the account.</param>
public sealed record GrantAdministratorCommand(string Email) : ICommand<AdministratorChange>;
