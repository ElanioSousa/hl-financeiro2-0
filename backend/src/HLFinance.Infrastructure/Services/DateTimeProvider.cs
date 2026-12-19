using HLFinance.Domain.Interfaces;

namespace HLFinance.Infrastructure.Services;

public sealed class DateTimeProvider : IDateTimeProvider
{
    private static readonly TimeZoneInfo BrazilTimeZone =
        TimeZoneInfo.FindSystemTimeZoneById("America/Fortaleza");

    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;

    public DateOnly TodayBrazil
    {
        get
        {
            var local = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, BrazilTimeZone);
            return DateOnly.FromDateTime(local.DateTime);
        }
    }
}
