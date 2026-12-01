// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Microsoft.AspNetCore.Identity;

namespace Sporeo.Identity.Infrastructure.Accounts;

/// <summary>
/// An account stored by ASP.NET Core Identity. The <see cref="Guid"/> key is the <c>sub</c> claim
/// and the <c>UserId</c> that other services know the account by.
/// </summary>
public sealed class User : IdentityUser<Guid>;
