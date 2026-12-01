// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Text.Json;
using System.Text.Json.Serialization;

namespace Sporeo.BuildingBlocks.Api.Problems;

/// <summary>
/// A stable error code in the problem types that describe the responses. The OpenAPI document publishes it as the
/// string enum of the codes of the service, <c>{Service}ErrorCode</c>.
/// </summary>
/// <param name="Value">The code, e.g. <c>Account.EmailTaken</c>.</param>
[JsonConverter(typeof(ErrorCodeJsonConverter))]
public readonly record struct ErrorCode(string Value)
{
    /// <inheritdoc />
    public override string ToString() => Value;
}

/// <summary>
/// Writes an <see cref="ErrorCode"/> as its string.
/// </summary>
internal sealed class ErrorCodeJsonConverter : JsonConverter<ErrorCode>
{
    public override ErrorCode Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        new(reader.GetString() ?? string.Empty);

    public override void Write(Utf8JsonWriter writer, ErrorCode value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.Value);
}
