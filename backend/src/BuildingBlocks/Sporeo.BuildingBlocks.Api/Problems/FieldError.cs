// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.BuildingBlocks.Api.Problems;

/// <summary>
/// One broken validation rule of a field.
/// </summary>
/// <param name="Code">The stable error code, which clients translate.</param>
/// <param name="Message">The message in English, for logs and developers.</param>
public sealed record FieldError(ErrorCode Code, string Message);
