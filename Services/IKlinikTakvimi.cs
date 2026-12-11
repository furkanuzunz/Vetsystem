namespace Vetsystem.Services;

public interface IKlinikTakvimi
{
    DateOnly Bugun { get; }
    DateTimeOffset UtcSimdi { get; }
}

public sealed class KlinikTakvimi(TimeProvider zaman) : IKlinikTakvimi
{
    private static readonly TimeZoneInfo Istanbul =
        TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");

    public DateTimeOffset UtcSimdi => zaman.GetUtcNow().ToUniversalTime();
    public DateOnly Bugun => DateOnly.FromDateTime(
        TimeZoneInfo.ConvertTime(UtcSimdi, Istanbul).DateTime);
}
