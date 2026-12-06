namespace ARealmRepopulated.Core.Services.Scenarios.Conditions;

public static class EorzeaTimeHelper {

    // Eorzea time, like real time, consists of 24 hours with 60 minutes of 60 seconds and is delivered as seconds ... so - nothing special.
    // The only difference to real time is that eorzea time runs approximately 20 times faster which does not matter for the calculations here.
    public static TimeOnly ToTimeOfDay(long timeInSeconds)
        => TimeOnly.MinValue.Add(TimeSpan.FromSeconds(timeInSeconds % (24 * 60 * 60)));

    /// <summary>Natural weather target for the most recent occurrence of a fixed ET.</summary>
    public static uint? GetWeatherTargetAt(long eorzeaSeconds, TimeOnly at) {
        if (eorzeaSeconds < 0)
            return null;
        const long daySeconds = 86400;
        var day = eorzeaSeconds / daySeconds;
        if (eorzeaSeconds % daySeconds < (long)at.ToTimeSpan().TotalSeconds)
            day--;
        if (day < 0)
            return null;

        // Weather periods start at 00:00, 08:00 and 16:00 ET.
        var periodHour = at.Hour / 8 * 8;
        var seed = unchecked((uint)day * 100u + (uint)((periodHour + 8) % 24));
        var mixed = (seed << 11) ^ seed;
        return ((mixed >> 8) ^ mixed) % 100u;
    }

    /// <summary>
    /// Inclusive start, exclusive end. A window that ends before it starts wraps around midnight; equal bounds cover the whole day.
    /// </summary>
    public static bool IsWithinWindow(TimeOnly time, TimeOnly start, TimeOnly end)
        => start == end || time.IsBetween(start, end);
}
