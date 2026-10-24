namespace Sporeo.Identity.Core.Email;

/// <summary>
/// Describes how long a link in an e-mail stays valid, in words the recipient reads.
/// </summary>
public static class LinkLifespan
{
    /// <summary>
    /// Describes the lifespan in whole hours when it has no leftover minutes, otherwise in minutes rounded up.
    /// </summary>
    /// <param name="lifespan">How long the link stays valid; the token options validate it to at least 5 minutes.</param>
    /// <returns>The description, e.g. <c>1 hour</c>, <c>2 hours</c> or <c>90 minutes</c>.</returns>
    public static string Describe(TimeSpan lifespan) =>
        lifespan.TotalMinutes % 60 == 0
            ? Plural((int)lifespan.TotalHours, "hour")
            : Plural((int)Math.Ceiling(lifespan.TotalMinutes), "minute");

    private static string Plural(int count, string unit) => count == 1 ? $"1 {unit}" : $"{count} {unit}s";
}
