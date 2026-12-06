using ARealmRepopulated.Data.Scenarios;

namespace ARealmRepopulated.Core.Services.Scenarios.Conditions;

public readonly record struct IngameConditionSnapshot(TimeOnly EorzeaTimeOfDay, byte Weather, Func<uint, TimeOnly, byte?>? WeatherAt = null);
public readonly record struct CustomConditionSnapshot(double? ChanceRoll);

public static class ScenarioConditionEvaluator {

    public static bool AreMet(IReadOnlyList<ScenarioCondition> conditions, IngameConditionSnapshot ingame)
        => AreMet(conditions, ingame, custom: null);

    public static bool AreMet(IReadOnlyList<ScenarioCondition> conditions, IngameConditionSnapshot ingame, CustomConditionSnapshot custom)
        => AreMet(conditions, ingame, (CustomConditionSnapshot?)custom);

    private static bool AreMet(IReadOnlyList<ScenarioCondition> conditions, IngameConditionSnapshot ingame, CustomConditionSnapshot? custom) {
        foreach (var condition in conditions) {
            // A historical weather lookup must fail closed if the source zone is unavailable.
            if (condition is ScenarioWeatherCondition { IsConfigured: true, AtTime: { } at } historical) {
                if (historical.WeatherTerritory == 0 || ingame.WeatherAt?.Invoke(historical.WeatherTerritory, at) is not { } weatherId || historical.WeatherIds.Contains(weatherId) == historical.Negate)
                    return false;
                continue;
            }
            if (!condition.IsConfigured || IsMet(condition, ingame, custom) is not { } isMet)
                continue;

            if (isMet == condition.Negate)
                return false;
        }
        return true;
    }

    private static bool? IsMet(ScenarioCondition condition, IngameConditionSnapshot ingame, CustomConditionSnapshot? custom) => condition switch {
        ScenarioEorzeaTimeCondition time => EorzeaTimeHelper.IsWithinWindow(ingame.EorzeaTimeOfDay, time.Start, time.End),
        ScenarioWeatherCondition weather => weather.WeatherIds.Contains(ingame.Weather),
        ScenarioChanceCondition chance => custom?.ChanceRoll is { } roll ? roll < chance.Percent : null,
        _ => true
    };
}
