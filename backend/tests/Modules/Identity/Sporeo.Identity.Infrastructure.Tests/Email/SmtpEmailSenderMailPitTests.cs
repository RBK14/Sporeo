// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Net.Http.Json;
using System.Text.Json.Serialization;
using FluentAssertions;
using MailKit.Security;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Sporeo.Identity.Core.Email;
using Sporeo.Identity.Core.Email.Model;
using Sporeo.Identity.Infrastructure.Configuration;
using Sporeo.Identity.Infrastructure.Email;

namespace Sporeo.Identity.Infrastructure.Tests.Email;

/// <summary>
/// Sends real e-mails to MailPit and reads them back through its HTTP API. MailPit runs in Docker, see
/// <see cref="MailPitServer"/>.
/// </summary>
public sealed class SmtpEmailSenderMailPitTests
{
    [Fact]
    public async Task SendAsync_ShouldDeliverTheMessageToMailPit()
    {
        var server = await MailPitServer.StartAsync();
        var subject = $"Sporeo delivery test {Guid.NewGuid():N}";
        var link = new Uri("https://app.sporeo.app/reset-password?userId=1&token=abc");
        var message = new EmailMessage(
            new EmailRecipient(Guid.NewGuid(), "player@sporeo.local"),
            "DeliveryTest",
            subject,
            EmailLayout.Text("Delivery test", ["Sent by the Identity tests."], new EmailAction("Open", link)),
            EmailLayout.Html("Delivery test", ["Sent by the Identity tests."], new EmailAction("Open", link)));
        var sender = new SmtpEmailSender(
            new SmtpClientFactory(),
            Options.Create(new SmtpOptions
            {
                Host = server.SmtpHost,
                Port = server.SmtpPort,
                Security = SecureSocketOptions.None,
                FromAddress = "no-reply@sporeo.app"
            }),
            NullLogger<SmtpEmailSender>.Instance);

        await sender.SendAsync(message);

        using var http = new HttpClient { BaseAddress = server.HttpUrl };
        var summary = await FindAsync(http, subject);
        summary.To.Should().ContainSingle().Which.Address.Should().Be("player@sporeo.local");
        summary.From.Address.Should().Be("no-reply@sporeo.app");

        var delivered = await http.GetFromJsonAsync<MailPitMessage>($"api/v1/message/{summary.Id}");
        delivered!.Text.Should().Contain(link.AbsoluteUri);
        delivered.Html.Should().Contain("Delivery test");
    }

    // MailPit indexes a message moments after accepting it.
    private static async Task<MailPitSummary> FindAsync(HttpClient http, string subject)
    {
        for (var attempt = 0; attempt < 20; attempt++)
        {
            var query = Uri.EscapeDataString($"subject:\"{subject}\"");
            var result = await http.GetFromJsonAsync<MailPitSearch>($"api/v1/search?query={query}");
            if (result?.Messages is [var summary])
            {
                return summary;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(250));
        }

        throw new InvalidOperationException($"MailPit has no message with the subject '{subject}'.");
    }

    private sealed record MailPitSearch([property: JsonPropertyName("messages")] IReadOnlyList<MailPitSummary> Messages);

    private sealed record MailPitSummary(
        [property: JsonPropertyName("ID")] string Id,
        [property: JsonPropertyName("From")] MailPitAddress From,
        [property: JsonPropertyName("To")] IReadOnlyList<MailPitAddress> To);

    private sealed record MailPitAddress([property: JsonPropertyName("Address")] string Address);

    private sealed record MailPitMessage(
        [property: JsonPropertyName("Text")] string Text,
        [property: JsonPropertyName("HTML")] string Html);
}
