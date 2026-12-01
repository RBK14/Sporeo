// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.Identity.Core.Administrators.Model;

namespace Sporeo.Identity.Core.Administrators.Commands.RevokeAdministrator;

/// <summary>
/// Command that revokes the <c>Admin</c> role and signs the account out of every device, unless it is the last
/// administrator. The account stays as an ordinary one. Only the administrator CLI sends it.
/// </summary>
/// <param name="Email">The e-mail address of the account.</param>
public sealed record RevokeAdministratorCommand(string Email) : ICommand<AdministratorChange>;
