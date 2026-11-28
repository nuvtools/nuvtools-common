using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NuvTools.Common.Dates.Enumerations;

namespace NuvTools.Common.Dates;

/// <summary>
/// Provides DI extensions for <see cref="IDateTimeService"/>.
/// </summary>
public static class DateTimeServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="IDateTimeService"/> as a singleton for the given <see cref="TimeZoneRegion"/>, reading
    /// the clock from the registered <see cref="TimeProvider"/>. <see cref="TimeProvider.System"/> is registered
    /// when none is, so a host or a test can register its own (e.g. <c>FakeTimeProvider</c>) instead.
    /// </summary>
    public static IServiceCollection AddDateTimeService(this IServiceCollection services, TimeZoneRegion region = TimeZoneRegion.Brasilia)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<IDateTimeService>(provider => new SystemDateTimeService(region, provider.GetRequiredService<TimeProvider>()));
        return services;
    }
}
