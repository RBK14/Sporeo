// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using MassTransit;
using Quartz;
using Sporeo.Fixtures.Application.Catalogs.Refresh;
using Sporeo.Fixtures.Worker.Jobs.Catalogs;

namespace Sporeo.Fixtures.Worker.Messaging.Catalogs;

/// <summary>
/// Fires <see cref="CatalogRefreshJob"/> in <see cref="CatalogRefreshMode.Manual"/> for a refresh requested by an
/// administrator. The job, not the consumer, calls the provider, so the refresh runs one at a time and honors the
/// cooldown.
/// </summary>
internal sealed class CatalogRefreshRequestedConsumer(
    ISchedulerFactory schedulerFactory,
    ILogger<CatalogRefreshRequestedConsumer> logger) : IConsumer<CatalogRefreshRequestedMessage>
{
    /// <inheritdoc />
    public async Task Consume(ConsumeContext<CatalogRefreshRequestedMessage> context)
    {
        var scheduler = await schedulerFactory.GetScheduler(context.CancellationToken);

        await scheduler.TriggerJob(
            CatalogRefreshJob.Key,
            CatalogRefreshJob.DataFor(CatalogRefreshMode.Manual),
            context.CancellationToken);

        logger.LogInformation(
            "Catalog refresh {RequestId} requested at {RequestedAt} was scheduled.",
            context.Message.RequestId,
            context.Message.RequestedAt);
    }
}
