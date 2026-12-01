// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Fixtures.Contracts.Common;

/// <summary>
/// An external data provider supported by the module.
/// </summary>
/// <param name="Key">The stable key used in provider filters and stored with synchronized records.</param>
/// <param name="DisplayName">The provider name shown to administrators.</param>
public sealed record ExternalProviderInfoResponse(string Key, string DisplayName);
