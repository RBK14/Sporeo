// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Gateway.Cors;

/// <summary>
/// The browser origins allowed to call the backend, bound from the <c>Cors</c> section. Nothing is allowed by default;
/// each environment lists its web apps, e.g. <c>http://localhost:5173</c>.
/// </summary>
public sealed class GatewayCorsOptions
{
    /// <summary>
    /// The configuration section the options are bound from.
    /// </summary>
    public const string SectionName = "Cors";

    /// <summary>
    /// Gets the allowed origins: scheme, host and port only, without a path or a trailing slash.
    /// </summary>
    public string[] AllowedOrigins { get; init; } = [];
}
