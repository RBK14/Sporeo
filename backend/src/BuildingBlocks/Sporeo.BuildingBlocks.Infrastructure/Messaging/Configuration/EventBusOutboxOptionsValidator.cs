// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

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
/// <para>
/// It runs once, while the bus is registered, on the <c>EventBus:Outbox</c> and <c>EventBus:Retry</c> sections of the
/// configuration: the outbox is configured before the container is built, so the retry options of <c>IOptions</c>,
/// including changes made in code, are not available yet.
/// </para>
/// </remarks>
internal static class EventBusOutboxOptionsValidator
{
    /// <summary>
    /// Validates the options read from the configuration.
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
