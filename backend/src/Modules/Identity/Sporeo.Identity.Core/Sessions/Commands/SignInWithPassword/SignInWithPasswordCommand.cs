// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.Identity.Core.Sessions.Model;

namespace Sporeo.Identity.Core.Sessions.Commands.SignInWithPassword;

/// <summary>
/// Command that signs an account in with its e-mail address and password.
/// A command, because a failed attempt counts towards the lockout.
/// </summary>
/// <param name="Email">The e-mail address of the account.</param>
/// <param name="Password">The password of the account.</param>
/// <param name="ClientId">The client that requests the tokens; decides which roles the tokens carry.</param>
public sealed record SignInWithPasswordCommand(string Email, string Password, string? ClientId)
    : ICommand<SignedInAccount>
{
    /// <inheritdoc />
    // The compiler-generated ToString would print the e-mail address and the password.
    public override string ToString() => $"{nameof(SignInWithPasswordCommand)} {{ ClientId = {ClientId} }}";
}
