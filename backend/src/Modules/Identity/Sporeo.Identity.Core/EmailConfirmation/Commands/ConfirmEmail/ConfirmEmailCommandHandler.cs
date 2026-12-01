// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Identity.Core.EmailConfirmation.Abstractions;

namespace Sporeo.Identity.Core.EmailConfirmation.Commands.ConfirmEmail;

internal sealed class ConfirmEmailCommandHandler(IEmailConfirmationService emailConfirmationService)
    : ICommandHandler<ConfirmEmailCommand>
{
    public Task<Result> Handle(ConfirmEmailCommand request, CancellationToken cancellationToken) =>
        emailConfirmationService.ConfirmAsync(request.UserId, request.Token, cancellationToken);
}
