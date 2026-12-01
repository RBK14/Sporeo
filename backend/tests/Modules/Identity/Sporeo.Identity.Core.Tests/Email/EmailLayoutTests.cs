// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using Sporeo.Identity.Core.Email;

namespace Sporeo.Identity.Core.Tests.Email;

public sealed class EmailLayoutTests
{
    private static readonly EmailAction Action = new(
        "Set a new password",
        new Uri("https://app.sporeo.app/reset-password?userId=1&token=abc"));

    [Fact]
    public void Html_ShouldContainTheHeadingParagraphsAndActionLink()
    {
        var html = EmailLayout.Html("Reset your password", ["First paragraph.", "Second paragraph."], Action);

        html.Should().Contain("Reset your password")
            .And.Contain("First paragraph.")
            .And.Contain("Second paragraph.")
            .And.Contain("Set a new password")
            .And.Contain("href=\"https://app.sporeo.app/reset-password?userId=1&amp;token=abc\"");
    }

    [Fact]
    public void Html_ShouldEncodeTheContent()
    {
        var html = EmailLayout.Html("<script>alert(1)</script>", ["Tom & <b>Jerry</b>"]);

        html.Should().NotContain("<script>")
            .And.NotContain("<b>")
            .And.Contain("&lt;script&gt;")
            .And.Contain("Tom &amp; &lt;b&gt;Jerry&lt;/b&gt;");
    }

    [Fact]
    public void Html_WithoutAction_ShouldHaveNoLink()
    {
        var html = EmailLayout.Html("Your account was deleted", ["Goodbye."]);

        html.Should().NotContain("<a ");
    }

    [Fact]
    public void Text_ShouldContainTheSameContentAndTheRawLink()
    {
        var text = EmailLayout.Text("Reset your password", ["First paragraph."], Action);

        text.Should().Contain("Reset your password")
            .And.Contain("First paragraph.")
            .And.Contain("Set a new password:")
            .And.Contain("https://app.sporeo.app/reset-password?userId=1&token=abc");
    }
}
