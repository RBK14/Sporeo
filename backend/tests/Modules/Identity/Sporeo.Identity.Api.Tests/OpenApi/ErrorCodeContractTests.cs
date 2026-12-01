// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Sporeo.Testing.AspNetCore.ErrorCodes;
using Sporeo.Identity.Api.Extensions;
using Errors = Sporeo.Identity.Core.Common.Errors;

namespace Sporeo.Identity.Api.Tests.OpenApi;

/// <summary>
/// The error codes are part of the contract of the Identity API: every code it can return is published, and the published
/// list changes only together with <c>error-codes.approved.txt</c>.
/// </summary>
public sealed class ErrorCodeContractTests
{
    [Fact]
    public void Codes_ShouldMatchTheApprovedList()
    {
        // Renaming or removing a code breaks the clients: change the approved list only on purpose.
        IdentityErrorCodes.Catalog.Codes.Should().Equal(ErrorCodeContract.ReadApprovedCodes("OpenApi/error-codes.approved.txt"));
    }

    [Fact]
    public void Validators_ShouldReportOnlyPublishedCodes()
    {
        using var services = new ServiceCollection().BuildServiceProvider();

        ErrorCodeContract.FindValidatorCodesOutsideCatalog(IdentityErrorCodes.Catalog, services, typeof(Errors).Assembly)
            .Should().BeEmpty();
    }

    [Fact]
    public void ErrorFactories_ShouldReturnOnlyPublishedCodes()
    {
        ErrorCodeContract.FindFactoryCodesOutsideCatalog(IdentityErrorCodes.Catalog, typeof(Errors))
            .Should().BeEmpty();
    }
}
