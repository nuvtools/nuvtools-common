using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using NUnit.Framework;
using NuvTools.Common.Dates;
using NuvTools.Common.Dates.Enumerations;

namespace NuvTools.Common.Tests.Dates;

[TestFixture]
public class SystemDateTimeServiceTests
{
    // 02:30 UTC on 29 Nov 2026 is still 23:30 on 28 Nov in Brasília (UTC-3, no daylight saving).
    private static readonly DateTimeOffset LateEveningInBrasilia = new(2026, 11, 29, 2, 30, 0, TimeSpan.Zero);

    private static SystemDateTimeService Brasilia(DateTimeOffset utcNow)
        => new(TimeZoneRegion.Brasilia, new FakeTimeProvider(utcNow));

    [Test]
    public void The_clock_comes_from_the_time_provider()
    {
        var service = Brasilia(LateEveningInBrasilia);

        Assert.Multiple(() =>
        {
            Assert.That(service.UtcNowOffset, Is.EqualTo(LateEveningInBrasilia));
            Assert.That(service.UtcNowOffset.Offset, Is.EqualTo(TimeSpan.Zero));
            Assert.That(service.UtcNow, Is.EqualTo(LateEveningInBrasilia.UtcDateTime));
            Assert.That(service.UtcNow.Kind, Is.EqualTo(DateTimeKind.Utc));
        });
    }

    [Test]
    public void NowOffset_is_the_same_instant_with_the_region_offset()
    {
        var service = Brasilia(LateEveningInBrasilia);

        Assert.Multiple(() =>
        {
            Assert.That(service.NowOffset, Is.EqualTo(LateEveningInBrasilia), "same instant");
            Assert.That(service.NowOffset.Offset, Is.EqualTo(TimeSpan.FromHours(-3)));
            Assert.That(service.Now, Is.EqualTo(new DateTime(2026, 11, 28, 23, 30, 0)));
        });
    }

    [Test]
    public void Today_is_the_region_date_not_the_utc_date()
    {
        var service = Brasilia(LateEveningInBrasilia);

        Assert.That(service.Today, Is.EqualTo(new DateOnly(2026, 11, 28)));
    }

    [Test]
    public void DateTimeOffset_conversions_keep_the_instant()
    {
        var service = Brasilia(LateEveningInBrasilia);

        var local = service.ConvertFromUtc(LateEveningInBrasilia);
        var utc = service.ConvertToUtc(new DateTimeOffset(2026, 11, 28, 23, 30, 0, TimeSpan.FromHours(-3)));

        Assert.Multiple(() =>
        {
            Assert.That(local, Is.EqualTo(LateEveningInBrasilia));
            Assert.That(local.Offset, Is.EqualTo(TimeSpan.FromHours(-3)));
            Assert.That(utc, Is.EqualTo(LateEveningInBrasilia));
            Assert.That(utc.Offset, Is.EqualTo(TimeSpan.Zero));
        });
    }

    [Test]
    public void DateTime_conversions_accept_any_kind()
    {
        var service = Brasilia(LateEveningInBrasilia);
        var utc = LateEveningInBrasilia.UtcDateTime;

        Assert.Multiple(() =>
        {
            Assert.That(service.ConvertFromUtc(utc), Is.EqualTo(new DateTime(2026, 11, 28, 23, 30, 0)));
            Assert.That(service.ConvertToUtc(new DateTime(2026, 11, 28, 23, 30, 0)), Is.EqualTo(utc));
            Assert.That(service.ConvertToUtc(utc), Is.EqualTo(utc), "a UTC value is returned as it is");
        });
    }

    [Test]
    public void TimeZone_is_the_region_zone()
    {
        IDateTimeService service = Brasilia(LateEveningInBrasilia);

        Assert.That(service.TimeZone.GetUtcOffset(LateEveningInBrasilia), Is.EqualTo(TimeSpan.FromHours(-3)));
    }

    [Test]
    public void AddDateTimeService_reads_a_registered_time_provider()
    {
        var fake = new FakeTimeProvider(LateEveningInBrasilia);
        var services = new ServiceCollection().AddSingleton<TimeProvider>(fake).AddDateTimeService();

        var service = services.BuildServiceProvider().GetRequiredService<IDateTimeService>();
        fake.Advance(TimeSpan.FromHours(1));

        Assert.Multiple(() =>
        {
            Assert.That(service.UtcNowOffset, Is.EqualTo(LateEveningInBrasilia.AddHours(1)));
            Assert.That(service.Today, Is.EqualTo(new DateOnly(2026, 11, 29)));
        });
    }

    [Test]
    public void AddDateTimeService_uses_the_system_clock_when_none_is_registered()
    {
        var service = new ServiceCollection().AddDateTimeService().BuildServiceProvider().GetRequiredService<IDateTimeService>();

        Assert.That(service.UtcNowOffset, Is.EqualTo(DateTimeOffset.UtcNow).Within(TimeSpan.FromMinutes(1)));
    }
}
