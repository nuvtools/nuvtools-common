using NuvTools.Common.Dates.Enumerations;

namespace NuvTools.Common.Dates;

/// <summary>
/// The current time and a configured time zone (<see cref="Region"/>), for code that needs the time people
/// live by: "today" for a due date, a time printed on a document. The clock itself comes from a
/// <see cref="TimeProvider"/>, so a test can drive it with a fake one.
/// </summary>
/// <remarks>
/// Instants (<see cref="UtcNowOffset"/>, <see cref="NowOffset"/>, the <see cref="DateTimeOffset"/>
/// conversions) carry their offset and compare correctly whatever zone they are shown in. Wall-clock values
/// (<see cref="Now"/>, the <see cref="DateTime"/> conversions) are the time on a clock in the region, with no
/// offset. Store instants in UTC.
/// </remarks>
public interface IDateTimeService
{
    /// <summary>The current instant as a UTC <see cref="DateTime"/>.</summary>
    DateTime UtcNow { get; }

    /// <summary>The current instant at +00:00.</summary>
    DateTimeOffset UtcNowOffset { get; }

    /// <summary>The current wall-clock time in the configured region.</summary>
    DateTime Now { get; }

    /// <summary>The current instant with the region's offset (e.g. -03:00 in Brasília).</summary>
    DateTimeOffset NowOffset { get; }

    /// <summary>
    /// Today's date in the configured region. A server usually runs in UTC, where after 21:00 in Brasília the
    /// date is already tomorrow; read calendar dates ("overdue", "not in the future") against this one.
    /// </summary>
    DateOnly Today => DateOnly.FromDateTime(Now);

    /// <summary>The configured region.</summary>
    TimeZoneRegion Region { get; }

    /// <summary>The configured region's time zone.</summary>
    TimeZoneInfo TimeZone => Region.GetTimeZoneInfo();

    /// <summary>Converts a UTC <see cref="DateTime"/> to the region's wall-clock time.</summary>
    DateTime ConvertFromUtc(DateTime utcDateTime);

    /// <summary>Converts the region's wall-clock time to a UTC <see cref="DateTime"/>.</summary>
    DateTime ConvertToUtc(DateTime localDateTime);

    /// <summary>Returns the same instant with the region's offset.</summary>
    DateTimeOffset ConvertFromUtc(DateTimeOffset utcDateTime);

    /// <summary>Returns the same instant at +00:00.</summary>
    DateTimeOffset ConvertToUtc(DateTimeOffset localDateTime);
}
