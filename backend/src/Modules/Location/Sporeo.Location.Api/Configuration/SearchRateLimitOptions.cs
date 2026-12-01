// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.ComponentModel.DataAnnotations;
using Sporeo.BuildingBlocks.Api.RateLimiting;

namespace Sporeo.Location.Api.Configuration;

/// <summary>
/// Per-client limits of the location search endpoints, which proxy a paid Google API.
/// </summary>
public sealed class SearchRateLimitOptions
{
    /// <summary>
    /// Configuration section name.
    /// </summary>
    public const string SectionName = "Search:RateLimiting";

    /// <summary>
    /// Gets the limit of suggestion requests. Called on every keystroke, so it allows short bursts.
    /// </summary>
    [Required]
    public SlidingWindowLimit Autocomplete { get; init; } = new() { PermitLimit = 30, Window = TimeSpan.FromSeconds(10) };

    /// <summary>
    /// Gets the limit of details requests. Called once per selected suggestion.
    /// </summary>
    [Required]
    public SlidingWindowLimit Details { get; init; } = new() { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) };
}
