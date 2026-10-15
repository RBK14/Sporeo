using System.Collections.Frozen;
using System.Globalization;
using Microsoft.Extensions.Logging;
using Sporeo.Fixtures.Application.Fixtures.Abstractions;
using Sporeo.Fixtures.Domain.Fixtures.Enums;
using Sporeo.Fixtures.Infrastructure.Integration.Observability;
using Sporeo.Fixtures.Domain.Common.ExternalProviders;
using Sporeo.Fixtures.Application.Common.ExternalProviders;

namespace Sporeo.Fixtures.Infrastructure.Integration.Providers.TheSportsDb;

/// <summary>
/// Maps TheSportsDB event payloads to application fixture DTOs.
/// </summary>
internal sealed class TheSportsDbFixtureMapper(ILogger<TheSportsDbFixtureMapper> logger)
{
    private static readonly ExternalProviderKey ProviderKey = KnownExternalProviders.TheSportsDb.Key;
    private const string DropReasonMissingId = "missing_id";
    private const string DropReasonInvalidDate = "invalid_date";

    // Status codes of every sport listed on https://www.thesportsdb.com/docs_api_data, plus the full-text values
    // some endpoints return instead (e.g. "Match Finished"). Interrupted and suspended events may resume later,
    // so they count as postponed.
    private static readonly FrozenDictionary<string, FixtureStatus> StatusByCode = new Dictionary<string, FixtureStatus>
    {
        ["NS"] = FixtureStatus.Scheduled,
        ["TBD"] = FixtureStatus.Scheduled,
        ["Not Started"] = FixtureStatus.Scheduled,

        ["1H"] = FixtureStatus.Live,
        ["HT"] = FixtureStatus.Live,
        ["2H"] = FixtureStatus.Live,
        ["ET"] = FixtureStatus.Live,
        ["BT"] = FixtureStatus.Live,
        ["P"] = FixtureStatus.Live,
        ["PT"] = FixtureStatus.Live,
        ["OT"] = FixtureStatus.Live,
        ["Q1"] = FixtureStatus.Live,
        ["Q2"] = FixtureStatus.Live,
        ["Q3"] = FixtureStatus.Live,
        ["Q4"] = FixtureStatus.Live,
        ["P1"] = FixtureStatus.Live,
        ["P2"] = FixtureStatus.Live,
        ["P3"] = FixtureStatus.Live,
        ["IN1"] = FixtureStatus.Live,
        ["IN2"] = FixtureStatus.Live,
        ["IN3"] = FixtureStatus.Live,
        ["IN4"] = FixtureStatus.Live,
        ["IN5"] = FixtureStatus.Live,
        ["IN6"] = FixtureStatus.Live,
        ["IN7"] = FixtureStatus.Live,
        ["IN8"] = FixtureStatus.Live,
        ["IN9"] = FixtureStatus.Live,
        ["S1"] = FixtureStatus.Live,
        ["S2"] = FixtureStatus.Live,
        ["S3"] = FixtureStatus.Live,
        ["S4"] = FixtureStatus.Live,
        ["S5"] = FixtureStatus.Live,

        ["FT"] = FixtureStatus.Finished,
        ["AET"] = FixtureStatus.Finished,
        ["PEN"] = FixtureStatus.Finished,
        ["AOT"] = FixtureStatus.Finished,
        ["AP"] = FixtureStatus.Finished,
        ["AW"] = FixtureStatus.Finished,
        ["AWD"] = FixtureStatus.Finished,
        ["WO"] = FixtureStatus.Finished,
        ["Match Finished"] = FixtureStatus.Finished,

        ["PST"] = FixtureStatus.Postponed,
        ["POST"] = FixtureStatus.Postponed,
        ["SUSP"] = FixtureStatus.Postponed,
        ["INT"] = FixtureStatus.Postponed,
        ["INTR"] = FixtureStatus.Postponed,

        ["CANC"] = FixtureStatus.Cancelled,
        ["ABD"] = FixtureStatus.Cancelled,
    }.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);

    public MapResult MapToDto(TheSportsDbEvent apiEvent, string relativePath)
    {
        if (string.IsNullOrWhiteSpace(apiEvent.IdEvent))
            return MapResult.Dropped(DropReasonMissingId);

        if (!TryParseStartDate(apiEvent.StrTimestamp, apiEvent.DateEvent, apiEvent.StrTime, out var startDate))
            return MapResult.Dropped(DropReasonInvalidDate);

        // Venue external id is not used for venue upsert; name/address matching is preferred.
        ExternalProviderFixtureVenueDto? venueDto = null;
        if (!string.IsNullOrWhiteSpace(apiEvent.StrVenue))
        {
            var venueProviderId = string.IsNullOrWhiteSpace(apiEvent.IdVenue)
                ? $"fallback-{apiEvent.StrVenue.Trim().Replace(" ", "-").ToLowerInvariant()}"
                : apiEvent.IdVenue;

            var country = string.IsNullOrWhiteSpace(apiEvent.StrCountry) ? null : apiEvent.StrCountry.Trim();

            venueDto = new ExternalProviderFixtureVenueDto(
                ProviderId: venueProviderId,
                ProviderKey: ProviderKey,
                Name: apiEvent.StrVenue,
                Street: null,
                City: null,
                Country: country,
                Latitude: null,
                Longitude: null);
        }

        return MapResult.Mapped(new ExternalProviderFixtureDto(
            ProviderId: apiEvent.IdEvent,
            ProviderKey: ProviderKey,
            Name: string.IsNullOrWhiteSpace(apiEvent.StrEvent) ? "Unknown Match" : apiEvent.StrEvent,
            SeasonName: string.IsNullOrWhiteSpace(apiEvent.StrSeason) ? "Unknown Season" : apiEvent.StrSeason,
            StartDate: startDate,
            Status: MapFixtureStatus(apiEvent.StrStatus, apiEvent.IdEvent, relativePath),
            Venue: venueDto));
    }

    private static bool TryParseStartDate(
        string? strTimestamp,
        string? dateEvent,
        string? strTime,
        out DateTimeOffset startDate)
    {
        if (!string.IsNullOrWhiteSpace(strTimestamp) &&
            TryParseAsUtc(strTimestamp.Trim(), out startDate))
        {
            return true;
        }

        if (!string.IsNullOrWhiteSpace(dateEvent) &&
            !string.IsNullOrWhiteSpace(strTime))
        {
            var raw = $"{dateEvent.Trim()} {strTime.Trim()}";
            if (TryParseAsUtc(raw, out startDate))
                return true;
        }

        startDate = default;
        return false;
    }

    private static bool TryParseAsUtc(string value, out DateTimeOffset startDate)
    {
        if (DateTimeOffset.TryParse(
                value,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                out startDate))
        {
            return true;
        }

        string[] formats =
        [
            "yyyy-MM-dd'T'HH:mm:ss",
            "yyyy-MM-dd'T'HH:mm:ssK",
            "yyyy-MM-dd'T'HH:mm:ss.FFFFFFFK",
            "yyyy-MM-dd HH:mm:ss",
            "yyyy-MM-dd HH:mm"
        ];

        if (DateTimeOffset.TryParseExact(
                value,
                formats,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                out startDate))
        {
            return true;
        }

        startDate = default;
        return false;
    }

    private FixtureStatus MapFixtureStatus(string? apiStatus, string eventId, string relativePath)
    {
        // Far-future events often come without a status yet.
        if (string.IsNullOrWhiteSpace(apiStatus))
            return FixtureStatus.Scheduled;

        if (StatusByCode.TryGetValue(apiStatus.Trim(), out var status))
            return status;

        FixturesIntegrationMetrics.UnknownStatuses.Add(
            1,
            new KeyValuePair<string, object?>("provider", ProviderKey.Value));

        logger.LogWarning(
            "Unknown TheSportsDb status '{ApiStatus}' for event {EventId} on {Path}; mapped to Unknown.",
            apiStatus,
            eventId,
            relativePath);

        return FixtureStatus.Unknown;
    }

    internal readonly record struct MapResult(ExternalProviderFixtureDto? Dto, string? DropReason)
    {
        public static MapResult Mapped(ExternalProviderFixtureDto dto) => new(dto, null);
        public static MapResult Dropped(string reason) => new(null, reason);
    }
}
