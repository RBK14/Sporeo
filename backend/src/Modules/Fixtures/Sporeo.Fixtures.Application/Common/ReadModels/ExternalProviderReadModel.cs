// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.Fixtures.Application.Common.ExternalProviders;
using Sporeo.Fixtures.Domain.Common.ExternalProviders;

namespace Sporeo.Fixtures.Application.Common.ReadModels;

/// <summary>
/// Identity of a record at the external data provider it was synchronized from.
/// </summary>
/// <param name="Key">The stable provider key.</param>
/// <param name="DisplayName">The provider name shown to administrators.</param>
/// <param name="Id">The identifier assigned by the provider.</param>
public sealed record ExternalProviderReadModel(string Key, string DisplayName, string Id)
{
    /// <summary>
    /// Builds the read model from stored values, resolving the display name from the (normalized) provider key.
    /// </summary>
    /// <param name="key">The stored provider key, or <see langword="null"/> for a locally created record.</param>
    /// <param name="id">The stored provider identifier, or <see langword="null"/> for a locally created record.</param>
    /// <returns>The read model, or <see langword="null"/> when the record is not linked to a provider.</returns>
    public static ExternalProviderReadModel? From(string? key, string? id)
    {
        if (key is null || id is null)
            return null;

        var providerKey = ExternalProviderKey.FromValue(key).Value;
        return new ExternalProviderReadModel(providerKey, KnownExternalProviders.GetDisplayName(providerKey), id);
    }
}
