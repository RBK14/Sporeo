// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Domain.Results;

namespace Sporeo.Fixtures.Domain.Common.ExternalProviders;

/// <summary>
/// Identity of a resource at an external data provider: the provider key and the identifier the provider assigned.
/// </summary>
public sealed record ExternalProviderRef
{
    private ExternalProviderRef(ExternalProviderKey providerKey, string providerId)
    {
        ProviderKey = providerKey;
        ProviderId = providerId;
    }

    /// <summary>
    /// Gets the key of the provider.
    /// </summary>
    public ExternalProviderKey ProviderKey { get; }

    /// <summary>
    /// Gets the identifier assigned by the provider.
    /// </summary>
    public string ProviderId { get; }

    /// <summary>
    /// Creates a validated provider identity.
    /// </summary>
    /// <param name="providerKey">The key of the provider.</param>
    /// <param name="providerId">The identifier assigned by the provider.</param>
    /// <returns>The identity, or a failure when the identifier is empty or too long.</returns>
    public static Result<ExternalProviderRef> Create(ExternalProviderKey providerKey, string? providerId)
    {
        ArgumentNullException.ThrowIfNull(providerKey);

        if (string.IsNullOrWhiteSpace(providerId))
            return Result.Failure<ExternalProviderRef>(Errors.ExternalProvider.EmptyProviderId);

        if (providerId.Length > FieldLengths.ProviderId)
            return Result.Failure<ExternalProviderRef>(Errors.ExternalProvider.ProviderIdTooLong);

        return new ExternalProviderRef(providerKey, providerId);
    }

    /// <summary>
    /// Restores an identity from persisted values; returns <see langword="null"/> when either part is missing.
    /// </summary>
    /// <param name="providerKey">The stored provider key.</param>
    /// <param name="providerId">The stored provider identifier.</param>
    /// <returns>The identity, or <see langword="null"/> for a record not linked to a provider.</returns>
    public static ExternalProviderRef? FromValues(ExternalProviderKey? providerKey, string? providerId) =>
        providerKey is null || string.IsNullOrWhiteSpace(providerId)
            ? null
            : new ExternalProviderRef(providerKey, providerId);

    /// <inheritdoc />
    public override string ToString() => $"{ProviderKey}/{ProviderId}";
}
