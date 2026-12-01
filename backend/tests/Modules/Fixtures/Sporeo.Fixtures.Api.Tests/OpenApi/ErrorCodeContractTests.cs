// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Sporeo.Testing.AspNetCore.ErrorCodes;
using Sporeo.Fixtures.Api.Extensions;
using ApplicationErrors = Sporeo.Fixtures.Application.Common.Errors;
using DomainErrors = Sporeo.Fixtures.Domain.Common.Errors;

namespace Sporeo.Fixtures.Api.Tests.OpenApi;

/// <summary>
/// The error codes are part of the contract of the Fixtures API: every code it can return is published, and the published
/// list changes only together with <c>error-codes.approved.txt</c>.
/// </summary>
public sealed class ErrorCodeContractTests
{
    [Fact]
    public void Codes_ShouldMatchTheApprovedList()
    {
        // Renaming or removing a code breaks the clients: change the approved list only on purpose.
        FixturesErrorCodes.Catalog.Codes.Should().Equal(ErrorCodeContract.ReadApprovedCodes("OpenApi/error-codes.approved.txt"));
    }

    [Fact]
    public void Validators_ShouldReportOnlyPublishedCodes()
    {
        using var services = new ServiceCollection().BuildServiceProvider();

        ErrorCodeContract.FindValidatorCodesOutsideCatalog(FixturesErrorCodes.Catalog, services, typeof(ApplicationErrors).Assembly)
            .Should().BeEmpty();
    }

    [Fact]
    public void ErrorFactories_ShouldReturnOnlyPublishedCodes()
    {
        ErrorCodeContract.FindFactoryCodesOutsideCatalog(FixturesErrorCodes.Catalog, typeof(DomainErrors), typeof(ApplicationErrors))
            .Should().BeEmpty();
    }
}
