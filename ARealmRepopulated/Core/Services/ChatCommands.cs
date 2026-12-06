using ARealmRepopulated.Core.Services.Scenarios;
using ARealmRepopulated.Windows;
using Dalamud.Game.Command;
using Dalamud.Plugin.Services;

namespace ARealmRepopulated.Core.Services;

public class ChatCommands(Plugin plugin, ICommandManager commandManager, ScenarioOrchestrator scenarioManager, DialogueWindow dialogueWindow) : IDisposable {
    
    private const string ArrpCommand = "/arrp";
    private const string ReloadArgument = "reload";
    private const string TalkCommand = "/arrptalk";

    public void Initialize() {
        commandManager.AddHandler(ArrpCommand, new CommandInfo(HandleArrpCommand) {
            ShowInHelp = true, HelpMessage = $"Opens the configuration window\n{ArrpCommand} {ReloadArgument} → Reloads the scenarios in the current area\n{ArrpCommand} talk → Talk with nearby scenario actors"
        });
        commandManager.AddHandler(TalkCommand, new CommandInfo((_, _) => dialogueWindow.IsOpen = true) {
            ShowInHelp = true, HelpMessage = "Talk with nearby scenario actors"
        });
    }

    private void HandleArrpCommand(string command, string args) {
        if (args.Trim().Equals(ReloadArgument, StringComparison.OrdinalIgnoreCase)) {
            scenarioManager.Reload();
        } else if (args.Trim().Equals("talk", StringComparison.OrdinalIgnoreCase)) {
            dialogueWindow.IsOpen = true;
        } else {
            plugin.ToggleConfigUI();
        }
    }

    public void Dispose() {
        commandManager.RemoveHandler(TalkCommand);
        commandManager.RemoveHandler(ArrpCommand);
        GC.SuppressFinalize(this);
    }
}
