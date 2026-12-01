// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Net;
using System.Text;
using Sporeo.Identity.Core.Email.Model;

namespace Sporeo.Identity.Core.Email;

/// <summary>
/// The markup shared by every e-mail: a heading, paragraphs and an optional action link, rendered as HTML and as
/// plain text from the same content. No template engine; each kind of e-mail passes its own texts.
/// </summary>
/// <remarks>
/// The HTML follows the look of the public website and the mobile app: a header in the brand gradient with the white
/// logo, a white card on the light slate background and a footer. It is built from tables with inline styles, the
/// markup e-mail clients (Outlook, Gmail) render reliably; the one style block only narrows the layout on phones.
/// </remarks>
public static class EmailLayout
{
    /// <summary>
    /// The white logo mark, served by the public website (<c>web-public/public</c>). Drawn at 32 px high, so the
    /// 64 px file stays sharp on high-density screens.
    /// </summary>
    private const string LogoUrl = "https://sporeo.app/sporeo-email-logo-64.png";

    private const string FontStack = "Roboto,'Segoe UI',Helvetica,Arial,sans-serif";

    private const string Head =
        $$"""
        <!DOCTYPE html>
        <html lang="en">
        <head>
        <meta charset="utf-8">
        <meta name="viewport" content="width=device-width,initial-scale=1">
        <meta name="color-scheme" content="light">
        <meta name="supported-color-schemes" content="light">
        <style>
        @media only screen and (max-width:620px){
        .sp-outer{padding:16px 12px 32px !important}
        .sp-header{padding:20px 24px !important}
        .sp-card{padding:28px 24px !important}
        .sp-button,.sp-button a{display:block !important;text-align:center !important}
        }
        </style>
        </head>
        <body style="margin:0;padding:0;background-color:#F4F7FA;">
        <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="background-color:#F4F7FA;">
        <tr><td class="sp-outer" align="center" style="padding:40px 16px;">
        <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="max-width:600px;font-family:{{FontStack}};">
        <tr><td class="sp-header" style="background-color:#2584FF;background-image:linear-gradient(135deg,#0D52CD 0%,#2584FF 60%,#5CE1FF 100%);border-radius:12px 12px 0 0;padding:24px 40px;">
        <table role="presentation" cellpadding="0" cellspacing="0" border="0"><tr>
        <td style="vertical-align:middle;padding-right:10px;"><img src="{{LogoUrl}}" width="31" height="32" alt="" style="display:block;border:0;width:31px;height:32px;"></td>
        <td style="vertical-align:middle;font-family:{{FontStack}};font-size:22px;font-weight:700;color:#FFFFFF;letter-spacing:0.2px;">Sporeo</td>
        </tr></table>
        </td></tr>
        <tr><td class="sp-card" style="background-color:#FFFFFF;border:1px solid #E2E8F0;border-top:0;border-radius:0 0 12px 12px;padding:40px;">
        """;

    private const string Foot =
        $$"""
        </td></tr>
        <tr><td align="center" style="padding:24px 40px 0;font-family:{{FontStack}};font-size:12px;line-height:1.5;color:#475569;">
        <p style="margin:0 0 6px;">You received this e-mail because of activity on your Sporeo account.</p>
        <p style="margin:0;">Sporeo &middot; <span style="color:#0D52CD;font-weight:700;">sporeo.app</span></p>
        </td></tr>
        </table>
        </td></tr>
        </table>
        </body>
        </html>
        """;

    private const string TextFooter = "You received this e-mail because of activity on your Sporeo account.\nSporeo · sporeo.app";

    /// <summary>
    /// Renders the HTML body. Every value is HTML-encoded, so text taken from user input cannot inject markup.
    /// </summary>
    /// <param name="heading">The heading.</param>
    /// <param name="paragraphs">The paragraphs, in order.</param>
    /// <param name="action">The link to follow, shown as a button and as a plain address below it.</param>
    /// <returns>The HTML document.</returns>
    public static string Html(string heading, IReadOnlyList<string> paragraphs, EmailAction? action = null)
    {
        var html = new StringBuilder(Head)
            .Append("<h1 style=\"margin:0 0 24px;font-family:").Append(FontStack)
            .Append(";font-size:24px;line-height:1.3;font-weight:800;color:#0F172A;\">")
            .Append(Encode(heading)).Append("</h1>");

        foreach (var paragraph in paragraphs)
        {
            html.Append("<p style=\"margin:0 0 16px;font-family:").Append(FontStack)
                .Append(";font-size:15px;line-height:1.6;color:#475569;\">")
                .Append(Encode(paragraph)).Append("</p>");
        }

        if (action is not null)
        {
            var url = Encode(action.Url.AbsoluteUri);

            // The button is a padded table cell around the link, so Outlook, which ignores padding on links,
            // still draws it at full size.
            html.Append("<table role=\"presentation\" cellpadding=\"0\" cellspacing=\"0\" border=\"0\" style=\"margin:24px 0 32px;\"><tr>")
                .Append("<td class=\"sp-button\" style=\"background-color:#0D52CD;border-radius:8px;\">")
                .Append("<a href=\"").Append(url).Append("\" style=\"display:inline-block;padding:14px 28px;font-family:")
                .Append(FontStack)
                .Append(";font-size:16px;font-weight:700;line-height:20px;color:#FFFFFF;text-decoration:none;border-radius:8px;\">")
                .Append(Encode(action.Label)).Append("</a></td></tr></table>")
                .Append("<div style=\"border-top:1px solid #E2E8F0;padding-top:20px;font-family:").Append(FontStack)
                .Append(";font-size:13px;line-height:1.5;color:#475569;\">")
                .Append("<p style=\"margin:0 0 6px;\">If the button does not work, copy this address into your browser:</p>")
                .Append("<a href=\"").Append(url).Append("\" style=\"color:#0D52CD;word-break:break-all;\">")
                .Append(url).Append("</a></div>");
        }

        return html.Append(Foot).ToString();
    }

    /// <summary>
    /// Renders the plain-text body from the same content as <see cref="Html"/>.
    /// </summary>
    /// <param name="heading">The heading.</param>
    /// <param name="paragraphs">The paragraphs, in order.</param>
    /// <param name="action">The link to follow, written as its label and address.</param>
    /// <returns>The plain text.</returns>
    public static string Text(string heading, IReadOnlyList<string> paragraphs, EmailAction? action = null)
    {
        var text = new StringBuilder().AppendLine(heading);

        foreach (var paragraph in paragraphs)
        {
            text.AppendLine().AppendLine(paragraph);
        }

        if (action is not null)
        {
            text.AppendLine().Append(action.Label).AppendLine(":").AppendLine(action.Url.AbsoluteUri);
        }

        return text.AppendLine().AppendLine("--").AppendLine(TextFooter).ToString();
    }

    /// <summary>
    /// Creates the e-mail with its subject, plain-text body and HTML body, all from the same content.
    /// </summary>
    /// <param name="recipient">The account the e-mail is sent to.</param>
    /// <param name="kind">The stable name of the kind of e-mail, logged instead of its content.</param>
    /// <param name="subject">The subject line.</param>
    /// <param name="heading">The heading.</param>
    /// <param name="paragraphs">The paragraphs, in order.</param>
    /// <param name="action">The link to follow, if any.</param>
    /// <returns>The rendered e-mail.</returns>
    public static EmailMessage Compose(
        EmailRecipient recipient,
        string kind,
        string subject,
        string heading,
        IReadOnlyList<string> paragraphs,
        EmailAction? action = null) =>
        new(recipient, kind, subject, Text(heading, paragraphs, action), Html(heading, paragraphs, action));

    /// <summary>
    /// Describes the lifespan in whole hours when it has no leftover minutes, otherwise in minutes rounded up.
    /// </summary>
    /// <param name="lifespan">How long the link stays valid; the token options validate it to at least 5 minutes.</param>
    /// <returns>The description, e.g. <c>1 hour</c>, <c>2 hours</c> or <c>90 minutes</c>.</returns>
    public static string DescribeLifespan(TimeSpan lifespan) =>
        lifespan.TotalMinutes % 60 == 0
            ? Plural((int)lifespan.TotalHours, "hour")
            : Plural((int)Math.Ceiling(lifespan.TotalMinutes), "minute");

    private static string Plural(int count, string unit) => count == 1 ? $"1 {unit}" : $"{count} {unit}s";

    private static string Encode(string value) => WebUtility.HtmlEncode(value);
}
