using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Options;

namespace Sporeo.BuildingBlocks.Infrastructure.Messaging.Configuration;

/// <summary>
/// Validates <see cref="EventBusOutboxOptions"/> against its own limits and, as a heuristic lower bound for the retries
/// of the senders, against the retry budget of this service.
/// </summary>
/// <remarks>
/// The retries of this service do not resend consumed messages themselves; the budget stands in for the retries of the
/// senders, which share the same defaults and cannot be read here. See <see cref="EventBusOutboxOptions"/>.
/// </remarks>
/// <param name="retryOptions">The retry budget of the consumers of the same service.</param>
internal sealed class EventBusOutboxOptionsValidator(IOptions<EventBusRetryOptions> retryOptions)
    : IValidateOptions<EventBusOutboxOptions>
{
    /// <inheritdoc />
    public ValidateOptionsResult Validate(string? name, EventBusOutboxOptions options) =>
        Validate(options, retryOptions.Value);

    /// <summary>
    /// Validates the options outside the options pipeline, for registrations that need the values right away.
    /// </summary>
    /// <param name="options">The outbox options.</param>
    /// <param name="retryOptions">The retry budget of the consumers of the same service.</param>
    /// <returns>The result of the validation.</returns>
    public static ValidateOptionsResult Validate(EventBusOutboxOptions options, EventBusRetryOptions retryOptions)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(retryOptions);

        var failures = new List<string>();

        var results = new List<ValidationResult>();
        if (!Validator.TryValidateObject(options, new ValidationContext(options), results, validateAllProperties: true))
        {
            failures.AddRange(results.Select(result =>
                $"{EventBusOutboxOptions.SectionName}: {result.ErrorMessage}"));
        }

        var retryBudget = GetRetryBudget(retryOptions);
        if (options.DuplicateDetectionWindow <= retryBudget)
        {
            failures.Add(
                $"{EventBusOutboxOptions.SectionName}:DuplicateDetectionWindow ({options.DuplicateDetectionWindow}) " +
                $"must be longer than the retry budget of {EventBusRetryOptions.SectionName} ({retryBudget}), " +
                "a lower bound for the retries of the senders.");
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }

    // An upper bound of the time between the first delivery and the last attempt: every redelivery waits at most
    // the maximum interval and every attempt retries in memory at most the maximum interval times.
    private static TimeSpan GetRetryBudget(EventBusRetryOptions retry) =>
        retry.RedeliveryMaxInterval * retry.RedeliveryLimit
        + retry.ImmediateMaxInterval * ((retry.ImmediateRetryLimit + 1) * (retry.RedeliveryLimit + 1));
}
