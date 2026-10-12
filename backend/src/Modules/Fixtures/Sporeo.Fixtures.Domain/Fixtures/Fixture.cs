using Sporeo.BuildingBlocks.Domain.Models;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Domain.Common;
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
    /// Gets the name of the external data provider, if the fixture originated from synchronization.
    /// </summary>
    public string? ExternalProviderName { get; private set; }

    /// <summary>
    /// Gets the identifier assigned by the external data provider, if the fixture originated from synchronization.
    /// </summary>
    public string? ExternalProviderId { get; private set; }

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
        string? externalProviderName,
        string? externalProviderId,
        bool isManuallyEdited) : base(id)
    {
        SportId = sportId;
        LeagueId = leagueId;
        SeasonId = seasonId;
        Name = name;
        StartDate = startDate;
        ExternalProviderName = externalProviderName;
        ExternalProviderId = externalProviderId;
        Status = FixtureStatus.Scheduled;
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
    /// <param name="providerName">The name of the external data provider.</param>
    /// <param name="providerId">The identifier assigned by the external data provider.</param>
    /// <returns>A successful result containing the new fixture, or a failure when validation fails.</returns>
    public static Result<Fixture> CreateFromProvider(
        SportId sportId,
        LeagueId? leagueId,
        SeasonId? seasonId,
        string name,
        DateTimeOffset startDate,
        string providerName,
        string providerId)
    {
        var nameValidation = ValidateName(name);
        if (nameValidation.IsFailure)
            return Result.Failure<Fixture>(nameValidation.Error);

        var providerValidation = ValidateProvider(providerName, providerId);
        if (providerValidation.IsFailure)
            return Result.Failure<Fixture>(providerValidation.Error);

        return new Fixture(
            FixtureId.New(),
            sportId,
            leagueId,
            seasonId,
            name,
            startDate,
            providerName,
            providerId,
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
    /// <returns>A successful result containing the new fixture, or a failure when validation fails.</returns>
    public static Result<Fixture> CreateManually(
        SportId sportId,
        LeagueId? leagueId,
        SeasonId? seasonId,
        string name,
        DateTimeOffset startDate)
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
            null,
            true);
    }

    /// <summary>
    /// Assigns a venue to the fixture.
    /// </summary>
    /// <param name="venueId">The identifier of the venue to assign.</param>
    /// <returns>A successful result when the venue is assigned; otherwise, a failure when the fixture cannot be modified.</returns>
    public Result AssignVenue(VenueId venueId)
    {
        var guard = EnsureModifiable();
        if (guard.IsFailure)
            return guard;

        VenueId = venueId;

        return Result.Success();
    }

    /// <summary>
    /// Removes the venue assignment from the fixture.
    /// </summary>
    /// <returns>A successful result when the venue is unassigned or no venue was assigned; otherwise, a failure when the fixture cannot be modified.</returns>
    public Result UnassignVenue()
    {
        if (VenueId is null)
            return Result.Success();

        var guard = EnsureModifiable();
        if (guard.IsFailure)
            return guard;

        VenueId = null;

        return Result.Success();
    }

    /// <summary>
    /// Updates the fixture with data received from an external provider.
    /// </summary>
    /// <param name="sportId">The sport to which the fixture belongs.</param>
    /// <param name="leagueId">The league to which the fixture belongs, if known.</param>
    /// <param name="seasonId">The season to which the fixture belongs, if known.</param>
    /// <param name="name">The display name of the fixture.</param>
    /// <param name="startDate">The scheduled start date and time.</param>
    /// <returns>A successful result when synchronization succeeds; otherwise, a failure when the fixture is locked, deleted, finished, or validation fails.</returns>
    public Result SyncExternalData(
        SportId sportId,
        LeagueId? leagueId,
        SeasonId? seasonId,
        string name,
        DateTimeOffset startDate)
    {
        return SyncFromProvider(sportId, leagueId, seasonId, name, startDate, Status, VenueId);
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

        if (Status != status)
        {
            var statusGuard = CheckRules(
                new FinishedFixtureIsImmutableRule(this),
                new InvalidFixtureStatusTransitionRule(Status, status));
            if (statusGuard.IsFailure)
                return statusGuard;
        }

        UpdateCoreFields(sportId, leagueId, seasonId, name, startDate);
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
    /// Releases a venue that is being deleted. Fixtures that have not taken place yet (postponed ones and scheduled
    /// ones starting after <paramref name="now"/>) lose the venue; played, finished and cancelled fixtures keep it
    /// for historical accuracy.
    /// </summary>
    /// <param name="venueId">The venue being deleted.</param>
    /// <param name="now">The current point in time.</param>
    /// <returns>A successful result. A no-op when the fixture is deleted, at another venue, or has already taken place.</returns>
    public Result ReleaseDeletedVenue(VenueId venueId, DateTimeOffset now)
    {
        if (IsDeleted || VenueId != venueId)
            return Result.Success();

        var hasNotTakenPlace = Status == FixtureStatus.Postponed
            || (Status == FixtureStatus.Scheduled && StartDate > now);
        if (!hasNotTakenPlace)
            return Result.Success();

        VenueId = null;

        return Result.Success();
    }

    /// <summary>
    /// Transitions the fixture to a new lifecycle status.
    /// </summary>
    /// <param name="newStatus">The requested status.</param>
    /// <returns>A successful result when the transition is allowed; otherwise, a failure when the transition is invalid or the fixture cannot be modified.</returns>
    public Result ChangeStatus(FixtureStatus newStatus)
    {
        if (Status == newStatus)
            return Result.Success();

        var deletedGuard = EnsureNotDeleted();
        if (deletedGuard.IsFailure)
            return deletedGuard;

        var guard = CheckRules(
            new FinishedFixtureIsImmutableRule(this),
            new InvalidFixtureStatusTransitionRule(Status, newStatus));
        if (guard.IsFailure)
            return guard;

        Status = newStatus;

        return Result.Success();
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
        if (string.IsNullOrWhiteSpace(ExternalProviderName) || string.IsNullOrWhiteSpace(ExternalProviderId))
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

    private Result EnsureModifiable()
    {
        var deletedGuard = EnsureNotDeleted();
        if (deletedGuard.IsFailure)
            return deletedGuard;

        return CheckRule(new FinishedFixtureIsImmutableRule(this));
    }

    private Result EnsureNotDeleted() =>
        IsDeleted
            ? Result.Failure(Errors.Fixture.Deleted)
            : Result.Success();

    private static Result ValidateName(string name) =>
        string.IsNullOrWhiteSpace(name)
            ? Result.Failure(Errors.Fixture.EmptyName)
            : Result.Success();

    private static Result ValidateProvider(string providerName, string providerId)
    {
        if (string.IsNullOrWhiteSpace(providerName))
            return Result.Failure(Errors.Fixture.EmptyProviderName);

        if (string.IsNullOrWhiteSpace(providerId))
            return Result.Failure(Errors.Fixture.EmptyProviderId);

        return Result.Success();
    }

    private void UpdateCoreFields(
        SportId sportId,
        LeagueId? leagueId,
        SeasonId? seasonId,
        string name,
        DateTimeOffset startDate)
    {
        SportId = sportId;
        LeagueId = leagueId ?? LeagueId;
        SeasonId = seasonId ?? SeasonId;
        Name = name;
        StartDate = startDate;
    }

#pragma warning disable CS8618
    /// <summary>
    /// Initializes a new instance of the <see cref="Fixture"/> class.
    /// Intended for use by object-relational mappers.
    /// </summary>
    private Fixture() { }
#pragma warning restore CS8618
}
