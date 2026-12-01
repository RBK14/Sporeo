// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Gateway.Errors;

/// <summary>
/// The log entries of the gateway's own errors that no other component logs. A timeout reaches YARP as a cancelled
/// request, which it logs below the Warning level the gateway keeps for its category.
/// </summary>
internal static partial class GatewayLog
{
    /// <summary>
    /// The category of the timeout entries.
    /// </summary>
    public const string TimeoutsCategory = "Sporeo.Gateway.Timeouts";

    /// <summary>
    /// Logs that a service did not answer within the request timeout. Only the path is logged, never the query.
    /// </summary>
    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "The service behind route {RouteId} did not answer {Method} {Path} in time ({Destination}).")]
    public static partial void LogServiceTimedOut(
        this ILogger logger,
        string routeId,
        string method,
        string path,
        string? destination);

    /// <summary>
    /// Logs that a request timed out before it was forwarded, e.g. while its token was validated.
    /// Only the path is logged, never the query.
    /// </summary>
    [LoggerMessage(Level = LogLevel.Warning, Message = "{Method} {Path} timed out before it was forwarded.")]
    public static partial void LogRequestTimedOutBeforeProxy(this ILogger logger, string method, string path);
}
