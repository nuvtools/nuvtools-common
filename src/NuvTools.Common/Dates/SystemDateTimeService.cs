using NuvTools.Common.Dates.Enumerations;

namespace NuvTools.Common.Dates;

/// <summary>
/// Default <see cref="IDateTimeService"/>: the clock comes from a <see cref="TimeProvider"/>
/// (<see cref="TimeProvider.System"/> unless one is given) and the zone from a <see cref="TimeZoneRegion"/>.
/// </summary>
public class SystemDateTimeService : IDateTimeService
{
    private readonly TimeProvider _timeProvider;
    private readonly TimeZoneInfo _timeZone;

    /// <summary>Uses the system clock.</summary>
    public SystemDateTimeService(TimeZoneRegion region = TimeZoneRegion.Brasilia)
        : this(region, TimeProvider.System)
    {
    }

    /// <summary>Uses the given clock, e.g. a <c>FakeTimeProvider</c> in a test.</summary>
    public SystemDateTimeService(TimeZoneRegion region, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);

        Region = region;
        _timeProvider = timeProvider;
        _timeZone = region.GetTimeZoneInfo();
    }

    public TimeZoneRegion Region { get; }

    public TimeZoneInfo TimeZone => _timeZone;

    public DateTimeOffset UtcNowOffset => _timeProvider.GetUtcNow();

    public DateTime UtcNow => UtcNowOffset.UtcDateTime;

    public DateTimeOffset NowOffset => TimeZoneInfo.ConvertTime(UtcNowOffset, _timeZone);

    public DateTime Now => NowOffset.DateTime;

    public DateOnly Today => DateOnly.FromDateTime(Now);

    public DateTime ConvertFromUtc(DateTime utcDateTime)
        => TimeZoneInfo.ConvertTimeFromUtc(AsUtc(utcDateTime), _timeZone);

    public DateTime ConvertToUtc(DateTime localDateTime) => localDateTime.Kind switch
    {
        DateTimeKind.Utc => localDateTime,
        DateTimeKind.Local => localDateTime.ToUniversalTime(),
        _ => TimeZoneInfo.ConvertTimeToUtc(localDateTime, _timeZone)
    };

    public DateTimeOffset ConvertFromUtc(DateTimeOffset utcDateTime)
        => TimeZoneInfo.ConvertTime(utcDateTime, _timeZone);

    public DateTimeOffset ConvertToUtc(DateTimeOffset localDateTime)
        => localDateTime.ToUniversalTime();

    /// <summary>A local-kind value is turned into UTC first; an unspecified one is taken as UTC.</summary>
    private static DateTime AsUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Local => value.ToUniversalTime(),
        DateTimeKind.Unspecified => DateTime.SpecifyKind(value, DateTimeKind.Utc),
        _ => value
    };
}
