// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.BuildingBlocks.Infrastructure.Tests.Messaging.RabbitMq;

/// <summary>
/// Runs the tests on the real broker and database one at a time, so their buses do not compete for the shared
/// containers.
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class EventBusRabbitMqCollection
{
    public const string Name = "EventBusRabbitMq";
}
