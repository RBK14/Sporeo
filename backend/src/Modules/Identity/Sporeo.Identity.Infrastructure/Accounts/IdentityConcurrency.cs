using Microsoft.AspNetCore.Identity;
using Sporeo.Identity.Infrastructure.Persistence;

namespace Sporeo.Identity.Infrastructure.Accounts;

/// <summary>
/// Retries <see cref="UserManager{TUser}"/> writes that collide on the concurrency stamp of an account.
/// </summary>
internal static class IdentityConcurrency
{
    // Every round of colliding writes lets at least one through, so this covers that many parallel writes per account.
    private const int MaxAttempts = 10;

    /// <summary>
    /// Runs a write and repeats it on fresh data while it fails with <see cref="IdentityErrorDescriber.ConcurrencyFailure"/>.
    /// </summary>
    /// <param name="dbContext">The context that tracks <paramref name="user"/>.</param>
    /// <param name="user">The account the write changes; reloaded before each retry.</param>
    /// <param name="write">The write to run.</param>
    /// <param name="operation">What the write does, for the exception message.</param>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the write fails for another reason or keeps colliding.
    /// </exception>
    public static async Task WriteAsync(
        IdentityDbContext dbContext,
        User user,
        Func<Task<IdentityResult>> write,
        string operation)
    {
        for (var attempt = 1; attempt <= MaxAttempts; attempt++)
        {
            var result = await write();
            if (result.Succeeded)
            {
                return;
            }

            if (!result.Errors.Any(error => error.Code == nameof(IdentityErrorDescriber.ConcurrencyFailure)))
            {
                throw new InvalidOperationException(
                    $"{operation} failed: {string.Join(", ", result.Errors.Select(error => error.Code))}.");
            }

            // A short random pause spreads out requests that would otherwise collide again in lockstep.
            // FindByIdAsync would return the same stale tracked entity, so the row is read again.
            await Task.Delay(Random.Shared.Next(5, 25));
            await dbContext.Entry(user).ReloadAsync();
        }

        throw new InvalidOperationException($"{operation} kept conflicting after {MaxAttempts} attempts.");
    }
}
