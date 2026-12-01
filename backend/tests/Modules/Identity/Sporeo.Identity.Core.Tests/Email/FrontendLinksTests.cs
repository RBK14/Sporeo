// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using Sporeo.Identity.Core.Email;

namespace Sporeo.Identity.Core.Tests.Email;

public sealed class FrontendLinksTests
{
    private static readonly Guid UserId = Guid.Parse("a1b2c3d4-0000-0000-0000-000000000001");

    [Fact]
    public void PasswordReset_ShouldLinkToTheResetPageWithTheUserIdAndToken()
    {
        var link = CreateLinks(new Uri("https://app.sporeo.app")).PasswordReset(UserId, "abc-123_x");

        link.AbsoluteUri.Should().Be(
            "https://app.sporeo.app/reset-password?userId=a1b2c3d4-0000-0000-0000-000000000001&token=abc-123_x");
    }

    [Fact]
    public void EmailConfirmation_ShouldLinkToTheConfirmationPageWithTheUserIdAndToken()
    {
        var link = CreateLinks(new Uri("https://app.sporeo.app")).EmailConfirmation(UserId, "abc");

        link.AbsoluteUri.Should().Be(
            "https://app.sporeo.app/confirm-email?userId=a1b2c3d4-0000-0000-0000-000000000001&token=abc");
    }

    [Theory]
    [InlineData("https://sporeo.app/app")]
    [InlineData("https://sporeo.app/app/")]
    public void PasswordReset_WithBaseUrlPath_ShouldKeepItWithOneSlash(string baseUrl)
    {
        var link = CreateLinks(new Uri(baseUrl), resetPasswordPath: "/reset-password/").PasswordReset(UserId, "abc");

        link.GetLeftPart(UriPartial.Path).Should().Be("https://sporeo.app/app/reset-password");
    }

    // A token that is not URL-safe must not break the query: '+' would become a space and '&' a new parameter.
    [Fact]
    public void PasswordReset_ShouldEscapeTheToken()
    {
        const string token = "a+b/c=d&e";

        var link = CreateLinks(new Uri("https://app.sporeo.app")).PasswordReset(UserId, token);

        link.Query.Should().EndWith("&token=a%2Bb%2Fc%3Dd%26e");
        Uri.UnescapeDataString(link.Query.Split("token=")[1]).Should().Be(token);
    }

    [Fact]
    public void Constructor_WithRelativeBaseUrl_ShouldThrow()
    {
        var create = () => CreateLinks(new Uri("/app", UriKind.Relative));

        create.Should().Throw<ArgumentException>();
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void PasswordReset_WithBlankToken_ShouldThrow(string token)
    {
        var build = () => CreateLinks(new Uri("https://app.sporeo.app")).PasswordReset(UserId, token);

        build.Should().Throw<ArgumentException>();
    }

    private static FrontendLinks CreateLinks(Uri baseUrl, string resetPasswordPath = "reset-password") =>
        new(baseUrl, resetPasswordPath, "confirm-email");
}
