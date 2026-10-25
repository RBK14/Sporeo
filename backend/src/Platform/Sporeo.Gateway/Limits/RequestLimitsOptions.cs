using System.ComponentModel.DataAnnotations;

namespace Sporeo.Gateway.Limits;

/// <summary>
/// The limits of every request that enters the gateway, bound from the <c>Limits</c> section.
/// </summary>
public sealed class RequestLimitsOptions
{
    /// <summary>
    /// The configuration section the options are bound from.
    /// </summary>
    public const string SectionName = "Limits";

    /// <summary>
    /// Gets the time a request may take, the service's response included. A route sets a longer one with its own
    /// <c>Timeout</c> in the <c>ReverseProxy</c> section. Keep it below the 100 seconds after which YARP gives up
    /// on a silent service by default.
    /// </summary>
    [Range(typeof(TimeSpan), "00:00:00.001", "1.00:00:00")]
    public TimeSpan RequestTimeout { get; init; } = TimeSpan.FromMinutes(1);

    /// <summary>
    /// Gets the largest request body in bytes.
    /// </summary>
    [Range(1, long.MaxValue)]
    public long MaxRequestBodySize { get; init; } = 1024 * 1024;
}
