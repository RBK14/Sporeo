using System.ComponentModel.DataAnnotations;

namespace Sporeo.Identity.Api.Configuration;

/// <summary>
/// Per-client limits of the endpoints that accept requests without an access token, and of the account deletion.
/// </summary>
public sealed class IdentityRateLimitOptions
{
    /// <summary>
    /// Configuration section name.
    /// </summary>
    public const string SectionName = "Identity:RateLimiting";

    /// <summary>
    /// Gets the limit of token requests that sign in with a password, and of any other grant.
    /// Slows down password guessing across many accounts from one address; the lockout protects each account on its own.
    /// </summary>
    [Required]
    public SlidingWindowLimit Password { get; init; } = new() { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) };

    /// <summary>
    /// Gets the limit of token requests that renew a session with a refresh token. Much higher than
    /// <see cref="Password"/>: the refresh token is a secret already, and behind carrier-grade NAT many users share
    /// one address, each refreshing every few minutes.
    /// </summary>
    [Required]
    public SlidingWindowLimit Refresh { get; init; } = new() { PermitLimit = 300, Window = TimeSpan.FromMinutes(1) };

    /// <summary>
    /// Gets the limit of sign-ups. It slows down bulk account creation and probing which e-mail addresses already
    /// have an account, but leaves room for many people signing up at once behind carrier-grade NAT, where they
    /// share one address; stronger protection (a CAPTCHA, a global limit) is planned after the MVP.
    /// </summary>
    [Required]
    public SlidingWindowLimit Register { get; init; } = new() { PermitLimit = 20, Window = TimeSpan.FromMinutes(10) };

    /// <summary>
    /// Gets the limit of password reset requests. Each one may send an e-mail, so it slows down flooding mailboxes
    /// from one address; it does not stop many addresses targeting one mailbox, which needs a limit per account.
    /// </summary>
    [Required]
    public SlidingWindowLimit ForgotPassword { get; init; } = new() { PermitLimit = 10, Window = TimeSpan.FromMinutes(15) };

    /// <summary>
    /// Gets the limit of password resets. Guessing a token is hopeless anyway; the limit keeps a client from
    /// hammering the password hashing.
    /// </summary>
    [Required]
    public SlidingWindowLimit ResetPassword { get; init; } = new() { PermitLimit = 20, Window = TimeSpan.FromMinutes(10) };

    /// <summary>
    /// Gets the limit of account deletions. Each one checks a password, so the limit keeps a client from hammering
    /// the password hashing; guessing with a stolen access token is stopped per account by the lockout.
    /// </summary>
    [Required]
    public SlidingWindowLimit DeleteAccount { get; init; } = new() { PermitLimit = 10, Window = TimeSpan.FromMinutes(15) };

    /// <summary>
    /// Gets the limit of e-mail confirmations. Guessing a token is hopeless anyway; the limit keeps a client from
    /// hammering the endpoint.
    /// </summary>
    [Required]
    public SlidingWindowLimit ConfirmEmail { get; init; } = new() { PermitLimit = 20, Window = TimeSpan.FromMinutes(10) };

    /// <summary>
    /// Gets the limit of requests for a new confirmation link. Each one may send an e-mail, so it slows down flooding
    /// mailboxes from one address, like <see cref="ForgotPassword"/>.
    /// </summary>
    [Required]
    public SlidingWindowLimit ResendConfirmation { get; init; } = new() { PermitLimit = 10, Window = TimeSpan.FromMinutes(15) };
}

/// <summary>
/// A sliding window limit applied to each client separately.
/// </summary>
public sealed class SlidingWindowLimit
{
    /// <summary>
    /// Gets how many requests a client may send within <see cref="Window"/>.
    /// </summary>
    [Range(1, 10_000)]
    public int PermitLimit { get; init; }

    /// <summary>
    /// Gets the length of the sliding window.
    /// </summary>
    public TimeSpan Window { get; init; }

    /// <summary>
    /// Gets how many segments the window is divided into; more segments release permits more smoothly.
    /// </summary>
    [Range(1, 100)]
    public int SegmentsPerWindow { get; init; } = 5;
}
