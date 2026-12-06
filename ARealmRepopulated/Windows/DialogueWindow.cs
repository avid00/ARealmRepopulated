using ARealmRepopulated.Core.Services.Scenarios;
using ARealmRepopulated.Core.Services.Windows;
using Dalamud.Bindings.ImGui;
using System.Numerics;

namespace ARealmRepopulated.Windows;

// Client-only conversation UI. Does not target actors or send game-network messages.
public sealed class DialogueWindow(ScenarioOrchestrator orchestrator)
    : ADalamudWindow("Nearby conversations###ARRPDialogue") {

    private (Guid Scenario, int Actor)? _selected;
    private DialogueOption? _reply;

    protected override void SetWindowOptions() {
        Size = new Vector2(430, 280);
        SizeCondition = ImGuiCond.FirstUseEver;
        Flags |= ImGuiWindowFlags.NoCollapse;
        AllowPinning = false;
        AllowClickthrough = false;
    }

    public override void OnClose() {
        _selected = null;
        _reply = null;
        base.OnClose();
    }

    public override void Draw() {
        var nearby = orchestrator.GetNearbyDialogueNpcs();
        var actor = _selected is { } key
            ? nearby.FirstOrDefault(n => n.ScenarioInstance == key.Scenario && n.ActorId == key.Actor)
            : null;

        if (actor == null) {
            _selected = null;
            _reply = null;
            ImGui.TextWrapped("Choose someone to speak with.");
            if (nearby.Count == 0)
                ImGui.TextWrapped("No available conversations. Move closer to a stationary NPC with dialogue enabled.");
            foreach (var npc in nearby) {
                ImGui.TextUnformatted($"{npc.Name} ({npc.Distance:0.0}y)");
                ImGui.SameLine();
                if (ImGui.SmallButton($"Talk##{npc.ScenarioInstance}_{npc.ActorId}"))
                    _selected = (npc.ScenarioInstance, npc.ActorId);
            }
            return;
        }

        ImGui.TextUnformatted(actor.Name);
        ImGui.Separator();
        if (_reply != null && !actor.Options.Contains(_reply))
            _reply = null;
        if (_reply is { } response) {
            ImGui.TextWrapped(response.Question);
            ImGui.Spacing();
            ImGui.TextWrapped(response.Answer);
            ImGui.Spacing();
            if (ImGui.Button("Ask another question"))
                _reply = null;
        } else {
            for (int index = 0; index < actor.Options.Count; index++) {
                var option = actor.Options[index];
                ImGui.TextWrapped(option.Question);
                if (ImGui.SmallButton($"Ask##{index}"))
                    _reply = option;
            }
        }

        if (ImGui.Button("End conversation")) {
            _selected = null;
            _reply = null;
        }
    }
}
