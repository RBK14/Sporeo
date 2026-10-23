using System.Net;
using System.Text;

namespace Sporeo.Identity.Core.Email;

/// <summary>
/// The markup shared by every e-mail: a heading, paragraphs and an optional action link, rendered as HTML and as
/// plain text from the same content. No template engine; each kind of e-mail passes its own texts.
/// </summary>
public static class EmailLayout
{
    /// <summary>
    /// Renders the HTML body. Every value is HTML-encoded, so text taken from user input cannot inject markup.
    /// </summary>
    /// <param name="heading">The heading.</param>
    /// <param name="paragraphs">The paragraphs, in order.</param>
    /// <param name="action">The link to follow, shown as a button and as a plain address below it.</param>
    /// <returns>The HTML document.</returns>
    public static string Html(string heading, IReadOnlyList<string> paragraphs, EmailAction? action = null)
    {
        var html = new StringBuilder()
            .Append("<!DOCTYPE html><html><head><meta charset=\"utf-8\"></head>")
            .Append("<body style=\"margin:0;padding:24px;font-family:Arial,sans-serif;color:#1f2937;\">")
            .Append("<h1 style=\"font-size:20px;\">").Append(Encode(heading)).Append("</h1>");

        foreach (var paragraph in paragraphs)
        {
            html.Append("<p style=\"font-size:14px;line-height:1.5;\">").Append(Encode(paragraph)).Append("</p>");
        }

        if (action is not null)
        {
            var url = Encode(action.Url.AbsoluteUri);
            html.Append("<p><a href=\"").Append(url)
                .Append("\" style=\"display:inline-block;padding:10px 16px;background:#2563eb;color:#ffffff;")
                .Append("text-decoration:none;border-radius:4px;\">")
                .Append(Encode(action.Label)).Append("</a></p>")
                .Append("<p style=\"font-size:12px;color:#6b7280;\">").Append(url).Append("</p>");
        }

        return html.Append("</body></html>").ToString();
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

        return text.ToString();
    }

    private static string Encode(string value) => WebUtility.HtmlEncode(value);
}
