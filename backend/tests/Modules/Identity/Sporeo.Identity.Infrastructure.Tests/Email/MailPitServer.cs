// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;

namespace Sporeo.Identity.Infrastructure.Tests.Email;

/// <summary>
/// Gives the delivery tests a MailPit server on one container per test process, started on first use in Docker.
/// </summary>
/// <remarks>
/// The image is the MailPit version the AppHost runs locally through its MailPit integration.
/// </remarks>
internal static class MailPitServer
{
    private const string Image = "axllent/mailpit:v1.31.2";
    private const ushort SmtpPort = 1025;
    private const ushort HttpPort = 8025;

    // The container is never disposed here: the Testcontainers resource reaper removes it when the test process exits.
    private static readonly Lazy<Task<IContainer>> Container =
        new(StartContainerAsync, LazyThreadSafetyMode.ExecutionAndPublication);

    /// <summary>
    /// Starts the shared container on first call and fails with a clear message when Docker is not running.
    /// </summary>
    /// <returns>The SMTP host and port and the address of the HTTP API.</returns>
    public static async Task<(string SmtpHost, int SmtpPort, Uri HttpUrl)> StartAsync()
    {
        var container = await Container.Value;

        return (
            container.Hostname,
            container.GetMappedPublicPort(SmtpPort),
            new UriBuilder(Uri.UriSchemeHttp, container.Hostname, container.GetMappedPublicPort(HttpPort)).Uri);
    }

    private static async Task<IContainer> StartContainerAsync()
    {
        var container = new ContainerBuilder(Image)
            .WithPortBinding(SmtpPort, assignRandomHostPort: true)
            .WithPortBinding(HttpPort, assignRandomHostPort: true)
            .WithWaitStrategy(Wait.ForUnixContainer()
                .UntilHttpRequestIsSucceeded(request => request.ForPort(HttpPort).ForPath("/livez")))
            .Build();

        try
        {
            await container.StartAsync();
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                $"Docker is required for these tests: the MailPit container ({Image}) could not be started.", ex);
        }

        return container;
    }
}
