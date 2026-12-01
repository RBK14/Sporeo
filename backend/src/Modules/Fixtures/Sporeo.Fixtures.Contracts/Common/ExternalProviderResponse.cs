// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Fixtures.Contracts.Common;

/// <summary>
/// External provider identity of a record that originated from synchronization.
/// </summary>
/// <param name="Key">The stable key of the external provider (for example <c>thesportsdb</c>).</param>
/// <param name="DisplayName">The provider name shown to administrators.</param>
/// <param name="Id">The identifier assigned by the external provider.</param>
public sealed record ExternalProviderResponse(string Key, string DisplayName, string Id);
