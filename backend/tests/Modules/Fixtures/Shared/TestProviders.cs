// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.Fixtures.Domain.Common.ExternalProviders;

namespace Sporeo.Fixtures.Testing;

/// <summary>
/// Builds external provider keys and identities for tests.
/// </summary>
internal static class TestProviders
{
    /// <summary>
    /// The key of the provider used by most tests.
    /// </summary>
    public const string DefaultKey = "thesportsdb";

    /// <summary>
    /// Creates a validated provider key.
    /// </summary>
    public static ExternalProviderKey Key(string key = DefaultKey) => ExternalProviderKey.Create(key).Value;

    /// <summary>
    /// Creates a validated provider identity.
    /// </summary>
    public static ExternalProviderRef Ref(string providerId, string key = DefaultKey) =>
        ExternalProviderRef.Create(Key(key), providerId).Value;
}
