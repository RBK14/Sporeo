// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using MassTransit.EntityFrameworkCoreIntegration;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Sporeo.Identity.Infrastructure.Tests.Accounts;

/// <summary>
/// Fails the save that writes the outbox message, the last step before the commit, after UserManager has already
/// saved its changes to the account within the transaction.
/// </summary>
internal sealed class FailOnOutboxSaveInterceptor : SaveChangesInterceptor
{
    public const string Message = "Saving the outbox message failed.";

    private Func<Exception>? _failure;
    private int _remainingFailures;

    public bool Enabled
    {
        set => FailWith(value ? () => new InvalidOperationException(Message) : null, int.MaxValue);
    }

    /// <summary>
    /// Fails the next <paramref name="times"/> saves of an outbox message with the exception, then lets them pass.
    /// </summary>
    public void FailWith(Func<Exception>? failure, int times)
    {
        _failure = failure;
        _remainingFailures = times;
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        if (_failure is not null &&
            _remainingFailures > 0 &&
            eventData.Context!.ChangeTracker.Entries<OutboxMessage>().Any())
        {
            _remainingFailures--;
            throw _failure();
        }

        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }
}
