// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using Microsoft.AspNetCore.Http.HttpResults;
using OpenIddict.Server.AspNetCore;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Identity.Api.Extensions;
using Sporeo.Identity.Core.Common;

namespace Sporeo.Identity.Api.Tests.Extensions;

public sealed class OAuthErrorResultsTests
{
    public static TheoryData<Error> SignInErrors() =>
    [
        Errors.SignIn.InvalidCredentials,
        Errors.SignIn.LockedOut,
        Errors.SignIn.EmailNotConfirmed,
        Errors.SignIn.SessionExpired
    ];

    [Theory]
    [MemberData(nameof(SignInErrors))]
    public void ToOAuthError_SignInError_ShouldBeInvalidGrantWithItsMessage(Error error)
    {
        var result = error.ToOAuthError().Should().BeOfType<ForbidHttpResult>().Subject;

        result.AuthenticationSchemes.Should().ContainSingle()
            .Which.Should().Be(OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        result.Properties!.Items[OpenIddictServerAspNetCoreConstants.Properties.Error].Should().Be("invalid_grant");
        result.Properties.Items[OpenIddictServerAspNetCoreConstants.Properties.ErrorDescription].Should().Be(error.Message);
        result.Properties.Parameters[OAuthErrorResults.ErrorCodeParameter].Should().Be(error.Code);
    }

    [Fact]
    public void ToOAuthError_ValidationError_ShouldBeInvalidRequest()
    {
        var error = new ValidationError([new Error("Email", "'Email' must not be empty.")]);

        var result = error.ToOAuthError().Should().BeOfType<ForbidHttpResult>().Subject;

        result.Properties!.Items[OpenIddictServerAspNetCoreConstants.Properties.Error].Should().Be("invalid_request");
        result.Properties.Parameters[OAuthErrorResults.ErrorCodeParameter].Should().Be(error.Code);
    }

    [Fact]
    public void ToOAuthError_UnmappedError_ShouldThrow()
    {
        var act = () => Errors.Account.EmailTaken.ToOAuthError();

        act.Should().Throw<InvalidOperationException>();
    }
}
