// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Gateway.Tests.Infrastructure;

/// <summary>
/// A gateway with the given settings and no running backends, for the tests of a configuration that must stop it:
/// the options are validated before the gateway forwards anything.
/// </summary>
public sealed class ConfiguredGatewayApiFactory(IReadOnlyDictionary<string, string> settings) : GatewayApiFactory
{
    protected override IReadOnlyDictionary<string, string> Settings => settings;
}
