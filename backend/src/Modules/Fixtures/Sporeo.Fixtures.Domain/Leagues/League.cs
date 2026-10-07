using Sporeo.BuildingBlocks.Domain.Models;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Domain.Common;
using Sporeo.Fixtures.Domain.Leagues.Events;
using Sporeo.Fixtures.Domain.Leagues.Rules;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;

namespace Sporeo.Fixtures.Domain.Leagues;

/// <summary>
/// Represents a sporting league belonging to a sport, with optional external provider linkage.
/// </summary>
public sealed class League : AggregateRoot<LeagueId>, IAuditable, IDeletable
{
    /// <summary>
    /// Gets the identifier of the sport to which the league belongs.
    /// </summary>
    public SportId SportId { get; private set; }

    /// <summary>
    /// Gets the display name of the league.
    /// </summary>
    public string Name { get; private set; }

    /// <summary>
    /// Gets the country in which the league operates, if specified.
    /// </summary>
    public string? Country { get; private set; }

    /// <summary>
    /// Gets the name of the external data provider, if the league originated from synchronization.
    /// </summary>
    public string? ExternalProviderName { get; private set; }

    /// <summary>
    /// Gets the identifier assigned by the external data provider, if the league originated from synchronization.
    /// </summary>
    public string? ExternalProviderId { get; private set; }

    /// <summary>
    /// Gets a value indicating whether this league is actively monitored for synchronization.
    /// </summary>
    public bool IsMonitored { get; private set; }

    /// <summary>
    /// Gets a value indicating whether the league has been manually edited and is locked from external synchronization.
    /// </summary>
    public bool IsManuallyEdited { get; private set; }

    /// <inheritdoc />
    public DateTimeOffset CreatedOn { get; private set; }

    /// <inheritdoc />
    public DateTimeOffset? ModifiedOn { get; private set; }

    /// <inheritdoc />
    public bool IsDeleted { get; private set; }

    /// <inheritdoc />
    public DateTimeOffset? DeletedOn { get; private set; }

    private League(
        LeagueId id,
        SportId sportId,
        string name,
        string? country,
        string? externalProviderName,
        string? externalProviderId,
        bool isMonitored,
        bool isManuallyEdited) : base(id)
    {
        SportId = sportId;
        Name = name;
        Country = country;
        ExternalProviderName = externalProviderName;
        ExternalProviderId = externalProviderId;
        IsMonitored = isMonitored;
        IsManuallyEdited = isManuallyEdited;
        IsDeleted = false;
    }

    /// <summary>
    /// Creates a league from external provider data.
    /// </summary>
    /// <param name="sportId">The sport to which the league belongs.</param>
    /// <param name="name">The display name of the league.</param>
    /// <param name="country">The country in which the league operates, if known.</param>
    /// <param name="providerName">The name of the external data provider.</param>
    /// <param name="providerId">The identifier assigned by the external data provider.</param>
    /// <param name="isMonitored">Whether the league should be actively monitored for synchronization. Defaults to <see langword="true"/>.</param>
    /// <returns>A successful result containing the new league, or a failure when validation fails.</returns>
    public static Result<League> CreateFromProvider(
        SportId sportId,
        string name,
        string? country,
        string providerName,
        string providerId,
        bool isMonitored = true)
    {
        var nameValidation = ValidateName(name);
        if (nameValidation.IsFailure)
            return Result.Failure<League>(nameValidation.Error);

        var providerValidation = ValidateProvider(providerName, providerId);
        if (providerValidation.IsFailure)
            return Result.Failure<League>(providerValidation.Error);

        var league = new League(
            LeagueId.New(),
            sportId,
            name,
            country,
            providerName,
            providerId,
            isMonitored,
            false);

        if (isMonitored)
            league.AddDomainEvent(new LeagueMonitoringEnabledDomainEvent(league.Id));
        
        return league;
    }

    /// <summary>
    /// Creates a league entered manually without external provider linkage.
    /// </summary>
    /// <param name="sportId">The sport to which the league belongs.</param>
    /// <param name="name">The display name of the league.</param>
    /// <param name="country">The country in which the league operates, if known.</param>
    /// <returns>A successful result containing the new league, or a failure when validation fails.</returns>
    public static Result<League> CreateManually(SportId sportId, string name, string? country)
    {
        var nameValidation = ValidateName(name);
        if (nameValidation.IsFailure)
            return Result.Failure<League>(nameValidation.Error);

        return new League(
            LeagueId.New(),
            sportId,
            name,
            country,
            null,
            null,
            false,
            true);
    }

    /// <summary>
    /// Updates the league with data received from an external provider.
    /// </summary>
    /// <param name="name">The display name of the league.</param>
    /// <param name="country">The country in which the league operates, if known.</param>
    /// <param name="sportId">The sport to which the league belongs.</param>
    /// <returns>A successful result when synchronization succeeds; otherwise, a failure when the league is locked, deleted, or validation fails.</returns>
    public Result SyncExternalData(string name, string? country, SportId sportId)
    {
        var guard = EnsureModifiable();
        if (guard.IsFailure)
            return guard;

        var syncGuard = CheckRule(new ManuallyEditedLeagueCannotBeSyncedRule(this));
        if (syncGuard.IsFailure)
            return syncGuard;

        var nameValidation = ValidateName(name);
        if (nameValidation.IsFailure)
            return nameValidation;

        UpdateCoreFields(name, country, sportId);

        return Result.Success();
    }

    /// <summary>
    /// Updates the league with manually entered data and locks it from external synchronization.
    /// </summary>
    /// <param name="name">The display name of the league.</param>
    /// <param name="country">The country in which the league operates, if known.</param>
    /// <returns>A successful result when the update succeeds; otherwise, a failure when the league cannot be modified or validation fails.</returns>
    /// <remarks>The sport of the league does not change; moving a league to another sport is not a manual correction.</remarks>
    public Result UpdateManually(string name, string? country)
    {
        var guard = EnsureModifiable();
        if (guard.IsFailure)
            return guard;

        var nameValidation = ValidateName(name);
        if (nameValidation.IsFailure)
            return nameValidation;

        UpdateCoreFields(name, country, SportId);
        IsManuallyEdited = true;

        return Result.Success();
    }

    /// <summary>
    /// Changes the monitoring status of the league for synchronization.
    /// Enabling monitoring requests the initial synchronization of the league's fixtures.
    /// </summary>
    /// <param name="isMonitored">Whether the league should be actively monitored for synchronization.</param>
    /// <returns>
    /// A successful result when the league is in the requested state; otherwise, a failure when the league is deleted,
    /// or when monitoring is enabled for a league that is not linked to an external provider.
    /// Idempotent: requesting the current state succeeds without changes, so disabling a deleted league succeeds as well.
    /// </returns>
    public Result ChangeMonitoringStatus(bool isMonitored)
    {
        if (IsMonitored == isMonitored)
            return Result.Success();

        var guard = EnsureModifiable();
        if (guard.IsFailure) return guard;

        // Fixtures are fetched by the provider league identifier, so a manual league could never be synchronized.
        if (isMonitored && !IsLinkedToProvider)
            return Result.Failure(Errors.League.NotLinkedToProvider);

        IsMonitored = isMonitored;

        if (IsMonitored)
            AddDomainEvent(new LeagueMonitoringEnabledDomainEvent(Id));

        return Result.Success();
    }

    /// <summary>
    /// Unlocks the league for external synchronization, allowing future updates from providers to be applied.
    /// </summary>
    /// <returns>A successful result when the league is unlocked; otherwise, a failure when the league is deleted or not linked to an external provider.</returns>
    public Result UnlockForSync()
    {
        var guard = EnsureModifiable();
        if (guard.IsFailure) return guard;

        // A manually created league is never matched by synchronization, so unlocking it would only hide that.
        if (!IsLinkedToProvider)
            return Result.Failure(Errors.League.NotLinkedToProvider);

        IsManuallyEdited = false;
        return Result.Success();
    }

    /// <summary>
    /// Determines whether the league originates from the given external provider entry.
    /// </summary>
    /// <param name="providerName">The external provider name.</param>
    /// <param name="providerId">The identifier assigned by the external provider.</param>
    /// <returns><see langword="true"/> when both values match exactly; otherwise, <see langword="false"/>.</returns>
    public bool HasProviderIdentity(string providerName, string providerId) =>
        string.Equals(ExternalProviderName, providerName, StringComparison.Ordinal)
        && string.Equals(ExternalProviderId, providerId, StringComparison.Ordinal);

    private bool IsLinkedToProvider =>
        !string.IsNullOrWhiteSpace(ExternalProviderName) && !string.IsNullOrWhiteSpace(ExternalProviderId);

    /// <summary>
    /// Soft-deletes the league and stops its monitoring so it is no longer synchronized.
    /// </summary>
    /// <returns>A successful result. Idempotent when the league is already deleted.</returns>
    public Result Delete()
    {
        if (IsDeleted)
            return Result.Success();

        IsDeleted = true;
        IsMonitored = false;
        return Result.Success();
    }

    private Result EnsureModifiable() =>
        EnsureNotDeleted();

    private Result EnsureNotDeleted() =>
        IsDeleted
            ? Result.Failure(Errors.League.Deleted)
            : Result.Success();

    private static Result ValidateName(string name) =>
        string.IsNullOrWhiteSpace(name)
            ? Result.Failure(Errors.League.EmptyName)
            : Result.Success();

    private static Result ValidateProvider(string providerName, string providerId)
    {
        if (string.IsNullOrWhiteSpace(providerName))
            return Result.Failure(Errors.League.EmptyProviderName);

        if (string.IsNullOrWhiteSpace(providerId))
            return Result.Failure(Errors.League.EmptyProviderId);

        return Result.Success();
    }

    private void UpdateCoreFields(string name, string? country, SportId sportId)
    {
        Name = name;
        Country = country;
        SportId = sportId;
    }

#pragma warning disable CS8618
    /// <summary>
    /// Initializes a new instance of the <see cref="League"/> class.
    /// Intended for use by object-relational mappers.
    /// </summary>
    private League() { }
#pragma warning restore CS8618
}
