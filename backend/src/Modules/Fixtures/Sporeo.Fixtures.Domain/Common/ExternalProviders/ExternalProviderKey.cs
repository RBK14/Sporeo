// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Sporeo.BuildingBlocks.Domain.Results;

namespace Sporeo.Fixtures.Domain.Common.ExternalProviders;

/// <summary>
/// Stable technical key of an external data provider (for example <c>thesportsdb</c>).
/// Identifies the provider in data and code; the display name is presentation metadata kept elsewhere.
/// </summary>
[JsonConverter(typeof(ExternalProviderKeyJsonConverter))]
public sealed partial record ExternalProviderKey
{
    private ExternalProviderKey(string value) => Value = value;

    /// <summary>
    /// Gets the key value: lowercase letters, digits and hyphens.
    /// </summary>
    public string Value { get; }

    /// <summary>
    /// Creates a validated provider key.
    /// </summary>
    /// <param name="value">The key value.</param>
    /// <returns>The key, or a failure when the value is empty, too long or contains characters other than <c>[a-z0-9-]</c>.</returns>
    public static Result<ExternalProviderKey> Create(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) ||
            value.Length > FieldLengths.ProviderKey ||
            !KeyPattern().IsMatch(value))
        {
            return Result.Failure<ExternalProviderKey>(Errors.ExternalProvider.InvalidKey);
        }

        return new ExternalProviderKey(value);
    }

    /// <summary>
    /// Restores a key from a trusted source, such as persisted data, without validation.
    /// The value is normalized to lowercase: the database compares provider keys case-insensitively,
    /// so a row may still hold a differently cased key (for example one written before keys were normalized).
    /// </summary>
    /// <param name="value">The stored key value.</param>
    /// <returns>The key.</returns>
    public static ExternalProviderKey FromValue(string value) => new(value.Trim().ToLowerInvariant());

    /// <inheritdoc />
    public override string ToString() => Value;

    [GeneratedRegex("^[a-z0-9-]+$", RegexOptions.CultureInvariant)]
    private static partial Regex KeyPattern();
}

/// <summary>
/// Serializes <see cref="ExternalProviderKey"/> as a plain JSON string.
/// </summary>
public sealed class ExternalProviderKeyJsonConverter : JsonConverter<ExternalProviderKey>
{
    /// <inheritdoc />
    public override ExternalProviderKey Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        ExternalProviderKey.FromValue(reader.GetString() ?? string.Empty);

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, ExternalProviderKey value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.Value);
}
