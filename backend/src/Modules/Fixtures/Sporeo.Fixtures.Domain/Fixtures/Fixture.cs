using Sporeo.BuildingBlocks.Domain.Models;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Domain.Common;
using Sporeo.Fixtures.Domain.Common.ExternalProviders;
using Sporeo.Fixtures.Domain.Fixtures.Enums;
using Sporeo.Fixtures.Domain.Fixtures.Rules;
using Sporeo.Fixtures.Domain.Fixtures.ValueObjects;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Sporeo.Fixtures.Domain.Seasons.ValueObjects;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;

namespace Sporeo.Fixtures.Domain.Fixtures;

/// <summary>
/// Represents a scheduled sporting event with lifecycle status, external provider linkage, and optional venue assignment.
/// </summary>
public sealed class Fixture : AggregateRoot<FixtureId>, IAuditable, IDeletable
{
    /// <summary>
    /// Gets the identifier of the venue where the fixture takes place, if assigned.
    /// </summary>
    public VenueId? VenueId { get; private set; }

    /// <summary>
    /// Gets the identifier of the sport to which the fixture belongs.
    /// </summary>
    public SportId SportId { get; private set; }

    /// <summary>
    /// Gets the identifier of the league to which the fixture belongs, if specified.
    /// </summary>
    public LeagueId? LeagueId { get; private set; }

    /// <summary>
    /// Gets the identifier of the season to which the fixture belongs, if specified.
    /// </summary>
    public SeasonId? SeasonId { get; private set; }

    /// <summary>
    /// Gets the display name of the fixture.
    /// </summary>
    public string Name { get; private set; }

    /// <summary>
    /// Gets the scheduled start date and time of the fixture.
    /// </summary>
    public DateTimeOffset StartDate { get; private set; }

    /// <summary>
    /// Gets the current lifecycle status of the fixture.
    /// </summary>
    public FixtureStatus Status { get; private set; }

    /// <summary>
    /// Gets the key of the external data provider, if the fixture originated from synchronization.
    /// </summary>
    public ExternalProviderKey? ExternalProviderKey { get; private set; }

    /// <summary>
    /// Gets the identifier assigned by the external data provider, if the fixture originated from synchronization.
    /// </summary>
    public string? ExternalProviderId { get; private set; }

    /// <summary>
    /// Gets the identity of the fixture at the external data provider, or <see langword="null"/> when it was created locally.
    /// </summary>
    public ExternalProviderRef? ExternalProviderRef => ExternalProviderRef.FromValues(ExternalProviderKey, ExternalProviderId);

    /// <summary>
    /// Gets a value indicating whether the fixture has been manually edited and is locked from external synchronization.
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

    private Fixture(
        FixtureId id,
        SportId sportId,
        LeagueId? leagueId,
        SeasonId? seasonId,
        string name,
        DateTimeOffset startDate,
        ExternalProviderRef? providerRef,
        FixtureStatus status,
        VenueId? venueId,
        bool isManuallyEdited) : base(id)
    {
        VenueId = venueId;
        SportId = sportId;
        LeagueId = leagueId;
        SeasonId = seasonId;
        Name = name;
        StartDate = startDate;
        ExternalProviderKey = providerRef?.ProviderKey;
        ExternalProviderId = providerRef?.ProviderId;
        Status = status;
        IsManuallyEdited = isManuallyEdited;
        IsDeleted = false;
    }

    /// <summary>
    /// Creates a fixture from external provider data.
    /// </summary>
    /// <param name="sportId">The sport to which the fixture belongs.</param>
    /// <param name="leagueId">The league to which the fixture belongs, if known.</param>
    /// <param name="seasonId">The season to which the fixture belongs, if known.</param>
    /// <param name="name">The display name of the fixture.</param>
    /// <param name="startDate">The scheduled start date and time.</param>
    /// <param name="providerRef">The identity of the fixture at the external data provider.</param>
    /// <param name="status">The lifecycle status reported by the provider.</param>
    /// <param name="venueId">The venue where the fixture takes place, if known.</param>
    /// <returns>A successful result containing the new fixture, or a failure when validation fails.</returns>
    public static Result<Fixture> CreateFromProvider(
        SportId sportId,
        LeagueId? leagueId,
        SeasonId? seasonId,
        string name,
        DateTimeOffset startDate,
        ExternalProviderRef providerRef,
        FixtureStatus status = FixtureStatus.Scheduled,
        VenueId? venueId = null)
    {
        var nameValidation = ValidateName(name);
        if (nameValidation.IsFailure)
            return Result.Failure<Fixture>(nameValidation.Error);

        ArgumentNullException.ThrowIfNull(providerRef);

        return new Fixture(
            FixtureId.New(),
            sportId,
            leagueId,
            seasonId,
            name,
            startDate,
            providerRef,
            status,
            venueId,
            false);
    }

    /// <summary>
    /// Creates a fixture entered manually without external provider linkage.
    /// </summary>
    /// <param name="sportId">The sport to which the fixture belongs.</param>
    /// <param name="leagueId">The league to which the fixture belongs, if known.</param>
    /// <param name="seasonId">The season to which the fixture belongs, if known.</param>
    /// <param name="name">The display name of the fixture.</param>
    /// <param name="startDate">The scheduled start date and time.</param>
    /// <param name="venueId">The venue where the fixture takes place, if known.</param>
    /// <returns>A successful result containing the new fixture, or a failure when validation fails.</returns>
    public static Result<Fixture> CreateManually(
        SportId sportId,
        LeagueId? leagueId,
        SeasonId? seasonId,
        string name,
        DateTimeOffset startDate,
        VenueId? venueId = null)
    {
        var nameValidation = ValidateName(name);
        if (nameValidation.IsFailure)
            return Result.Failure<Fixture>(nameValidation.Error);

        return new Fixture(
            FixtureId.New(),
            sportId,
            leagueId,
            seasonId,
            name,
            startDate,
            null,
            FixtureStatus.Scheduled,
            venueId,
            true);
    }

    /// <summary>
    /// Atomically applies a full external provider snapshot (core fields, status, and optional venue).
    /// All domain rules are evaluated before any state is mutated.
    /// </summary>
    /// <param name="sportId">The sport to which the fixture belongs.</param>
    /// <param name="leagueId">The league to which the fixture belongs, if known.</param>
    /// <param name="seasonId">The season to which the fixture belongs, if known.</param>
    /// <param name="name">The display name of the fixture.</param>
    /// <param name="startDate">The scheduled start date and time.</param>
    /// <param name="status">The lifecycle status reported by the provider.</param>
    /// <param name="venueId">The venue to assign, or <see langword="null"/> to leave the current assignment unchanged.</param>
    /// <returns>A successful result when synchronization succeeds; otherwise a failure without partial mutation.</returns>
    public Result SyncFromProvider(
        SportId sportId,
        LeagueId? leagueId,
        SeasonId? seasonId,
        string name,
        DateTimeOffset startDate,
        FixtureStatus status,
        VenueId? venueId)
    {
        var guard = EnsureModifiable();
        if (guard.IsFailure)
            return guard;

        var syncGuard = CheckRule(new ManuallyEditedFixtureCannotBeSyncedRule(this));
        if (syncGuard.IsFailure)
            return syncGuard;

        var nameValidation = ValidateName(name);
        if (nameValidation.IsFailure)
            return nameValidation;

        var transitionGuard = CheckRule(new InvalidFixtureStatusTransitionRule(Status, status));
        if (transitionGuard.IsFailure)
            return transitionGuard;

        SportId = sportId;
        LeagueId = leagueId ?? LeagueId;
        SeasonId = seasonId ?? SeasonId;
        Name = name;
        StartDate = startDate;
        Status = status;

        if (venueId is not null)
            VenueId = venueId;

        return Result.Success();
    }

    /// <summary>
    /// Corrects the name, start date and venue of the fixture on behalf of an administrator
    /// and locks it from external synchronization. Sport, league and season stay unchanged.
    /// All domain rules are evaluated before any state is mutated.
    /// </summary>
    /// <param name="name">The display name of the fixture.</param>
    /// <param name="startDate">The scheduled start date and time.</param>
    /// <param name="venueId">The venue where the fixture takes place, or <see langword="null"/> to remove the venue.
    /// The caller is responsible for passing an existing, non-deleted venue.</param>
    /// <returns>A successful result when the correction succeeds; otherwise, a failure when the fixture cannot be modified or validation fails.</returns>
    public Result CorrectManually(string name, DateTimeOffset startDate, VenueId? venueId)
    {
        var guard = EnsureModifiable();
        if (guard.IsFailure)
            return guard;

        var nameValidation = ValidateName(name);
        if (nameValidation.IsFailure)
            return nameValidation;

        Name = name;
        StartDate = startDate;
        VenueId = venueId;
        IsManuallyEdited = true;

        return Result.Success();
    }

    /// <summary>
    /// Releases a venue that is being deleted. Fixtures that have not taken place yet (postponed ones, and scheduled
    /// or unknown ones starting after <paramref name="now"/>) lose the venue; played, finished and cancelled fixtures
    /// keep it for historical accuracy.
    /// </summary>
    /// <param name="venueId">The venue being deleted.</param>
    /// <param name="now">The current point in time.</param>
    /// <remarks>A no-op when the fixture is deleted, at another venue, or has already taken place.</remarks>
    public void ReleaseDeletedVenue(VenueId venueId, DateTimeOffset now)
    {
        if (IsDeleted || VenueId != venueId)
            return;

        var hasNotTakenPlace = Status == FixtureStatus.Postponed
            || (Status is FixtureStatus.Scheduled or FixtureStatus.Unknown && StartDate > now);
        if (!hasNotTakenPlace)
            return;

        VenueId = null;
    }

    /// <summary>
    /// Changes the lifecycle status on behalf of an administrator and locks the fixture from external synchronization,
    /// so the provider cannot overwrite the status. Follows <see cref="InvalidManualFixtureStatusTransitionRule"/>:
    /// scheduled and postponed fixtures can move between each other or become cancelled or finished, and a cancelled
    /// fixture can be restored to scheduled or postponed. A finished fixture cannot be changed.
    /// </summary>
    /// <param name="newStatus">The requested status.</param>
    /// <returns>A successful result when the status is changed; otherwise, a failure when the fixture is deleted or finished, or the transition is not allowed. Idempotent when the fixture already has the status (it is still locked from synchronization).</returns>
    public Result ChangeStatusManually(FixtureStatus newStatus)
    {
        // Checked before the unchanged-status shortcut, so a deleted or finished fixture is never locked.
        var guard = EnsureModifiable();
        if (guard.IsFailure)
            return guard;

        if (Status != newStatus)
        {
            var transitionGuard = CheckRule(new InvalidManualFixtureStatusTransitionRule(Status, newStatus));
            if (transitionGuard.IsFailure)
                return transitionGuard;

            Status = newStatus;
        }

        IsManuallyEdited = true;

        return Result.Success();
    }

    /// <summary>
    /// Unlocks the fixture for external synchronization, allowing future updates from providers to be applied.
    /// </summary>
    /// <returns>A successful result when the fixture is unlocked; otherwise, a failure when the fixture cannot be modified, is not linked to an external provider, or is cancelled.</returns>
    public Result UnlockForSync()
    {
        var guard = EnsureModifiable();
        if (guard.IsFailure) return guard;

        // A manually created fixture is never matched by synchronization, so unlocking it would only hide that.
        if (ExternalProviderRef is null)
            return Result.Failure(Errors.Fixture.NotLinkedToProvider);

        // Cancelled is terminal, so every later provider snapshot would be rejected as an invalid transition.
        if (Status == FixtureStatus.Cancelled)
            return Result.Failure(Errors.Fixture.CancelledCannotBeUnlocked);

        IsManuallyEdited = false;
        return Result.Success();
    }

    /// <summary>
    /// Soft-deletes the fixture.
    /// </summary>
    /// <returns>A successful result. Idempotent when the fixture is already deleted.</returns>
    public Result Delete()
    {
        if (IsDeleted)
            return Result.Success();

        IsDeleted = true;

        return Result.Success();
    }

    private Result EnsureModifiable() =>
        IsDeleted
            ? Result.Failure(Errors.Fixture.Deleted)
            : CheckRule(new FinishedFixtureIsImmutableRule(this));

    private static Result ValidateName(string name) =>
        string.IsNullOrWhiteSpace(name)
            ? Result.Failure(Errors.Fixture.EmptyName)
            : Result.Success();

#pragma warning disable CS8618
    /// <summary>
    /// Initializes a new instance of the <see cref="Fixture"/> class.
    /// Intended for use by object-relational mappers.
    /// </summary>
    private Fixture() { }
#pragma warning restore CS8618
}
