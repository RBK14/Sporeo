// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentValidation;
using Sporeo.BuildingBlocks.Application.Validation;
using Sporeo.Fixtures.Application.Common.Validation;
using DomainErrors = Sporeo.Fixtures.Domain.Common.Errors;
using FieldLengths = Sporeo.Fixtures.Domain.Common.FieldLengths;

namespace Sporeo.Fixtures.Application.Venues.Commands.UpdateVenueMetadata;

internal sealed class UpdateVenueMetadataCommandValidator : AbstractValidator<UpdateVenueMetadataCommand>
{
    public UpdateVenueMetadataCommandValidator()
    {
        RuleFor(command => command.Name)
            .NotEmpty()
            .WithError(DomainErrors.Venue.EmptyName);

        RuleFor(command => command.Name).WithinLength(FieldLengths.VenueName);
    }
}
