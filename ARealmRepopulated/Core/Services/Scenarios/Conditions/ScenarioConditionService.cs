using ARealmRepopulated.Infrastructure;
using FFXIVClientStructs.FFXIV.Client.Graphics.Environment;
using FFXIVClientStructs.FFXIV.Client.System.Framework;

namespace ARealmRepopulated.Core.Services.Scenarios.Conditions;

public unsafe class ScenarioConditionService(ArrpTerritoryData territoryData) {

    public IngameConditionSnapshot TakeSnapshot() {
        var framework = Framework.Instance();
        var envManager = EnvManager.Instance();

        long? eorzeaSeconds = framework != null ? framework->ClientTime.EorzeaTime : null;
        return new(
            framework != null ? EorzeaTimeHelper.ToTimeOfDay(framework->ClientTime.EorzeaTime) : TimeOnly.MinValue,
            envManager != null ? envManager->ActiveWeather : (byte)0,
            (territory, at) => eorzeaSeconds is { } seconds ? territoryData.GetWeatherAt(territory, seconds, at) : null);
    }
}
