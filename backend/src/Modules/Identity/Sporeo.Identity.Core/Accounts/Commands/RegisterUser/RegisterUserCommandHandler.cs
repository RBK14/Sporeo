// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Identity.Core.Accounts.Abstractions;
using Sporeo.Identity.Core.Accounts.Model;

namespace Sporeo.Identity.Core.Accounts.Commands.RegisterUser;

internal sealed class RegisterUserCommandHandler(IAccountService accountService)
    : ICommandHandler<RegisterUserCommand, Guid>
{
    public Task<Result<Guid>> Handle(RegisterUserCommand request, CancellationToken cancellationToken) =>
        // Sign-up always grants the User role only; a role is never taken from the request.
        // The address stays unconfirmed until the optional confirmation flow, which sign-in ignores unless enabled.
        accountService.CreateAsync(
            new NewAccount(
                request.Email.Trim(),
                request.Password,
                [Roles.User],
                EmailConfirmed: false,
                request.DisplayName.Trim()),
            cancellationToken);
}
