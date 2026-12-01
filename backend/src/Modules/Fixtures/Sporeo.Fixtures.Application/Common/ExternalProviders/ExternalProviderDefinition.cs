// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.Fixtures.Domain.Common.ExternalProviders;

namespace Sporeo.Fixtures.Application.Common.ExternalProviders;

/// <summary>
/// Metadata of an external data provider supported by the module.
/// </summary>
/// <param name="Key">The stable technical key stored with synchronized data.</param>
/// <param name="DisplayName">The name shown to administrators.</param>
public sealed record ExternalProviderDefinition(ExternalProviderKey Key, string DisplayName);
