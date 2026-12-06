using ARealmRepopulated.Core.Services.Scenarios;
using ARealmRepopulated.Core.Services.Windows;
using Dalamud.Bindings.ImGui;
using Dalamud.Plugin.Services;
using System.Numerics;

namespace ARealmRepopulated.Windows;

// Client-only UI. Native actor targetability and game-network messages remain untouched.
public sealed class DialogueWindow(ScenarioOrchestrator orchestrator, IGameGui gameGui)
    : ADalamudWindow("Conversation###ARRPDialogue") {

    private (Guid Scenario, int Actor)? _selected;
    private DialogueOption? _reply;
    private bool _opening;

    protected override void SetWindowOptions() {
        Size = new Vector2(500, 200);
        SizeCondition = ImGuiCond.FirstUseEver;
        Flags |= ImGuiWindowFlags.NoCollapse;
        AllowPinning = false;
        AllowClickthrough = false;
    }

    private void OpenNpc(NearbyDialogueNpc npc) {
        _selected = (npc.ScenarioInstance, npc.ActorId);
        _reply = null;
        _opening = true;
        IsOpen = true;
    }

    public override void OnClose() {
        _selected = null;
        _reply = null;
        _opening = false;
        base.OnClose();
    }

    // Each prompt is its own small input-enabled window; no full-screen input capture.
    public void DrawPrompts() {
        if (IsOpen)
            return;
        var viewport = ImGui.GetMainViewport();
        var min = viewport.Pos;
        var max = min + viewport.Size;
        var used = new List<Vector2>();
        foreach (var npc in orchestrator.GetNearbyDialogueNpcs()) {
            if (!gameGui.WorldToScreen(npc.Anchor, out var screen) ||
                !float.IsFinite(screen.X) || !float.IsFinite(screen.Y))
                continue;
            var pos = screen - new Vector2(25, 38);
            if (pos.X < min.X || pos.Y < min.Y || pos.X > max.X - 70 || pos.Y > max.Y - 35)
                continue;
            if (used.Any(p => Vector2.DistanceSquared(p, pos) < 60 * 60))
                continue;
            used.Add(pos);
            ImGui.SetNextWindowPos(pos, ImGuiCond.Always);
            ImGui.SetNextWindowBgAlpha(0.85f);
            var flags = ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoSavedSettings |
                ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoMove |
                ImGuiWindowFlags.NoFocusOnAppearing | ImGuiWindowFlags.NoNav;
            var visible = ImGui.Begin($"###ARRPTalk_{npc.ScenarioInstance}_{npc.ActorId}", flags);
            try {
                if (visible && ImGui.SmallButton("Talk"))
                    OpenNpc(npc);
            } finally {
                ImGui.End();
            }
            if (IsOpen)
                break;
        }
    }

    public override void Draw() {
        var nearby = orchestrator.GetNearbyDialogueNpcs();
        var actor = _selected is { } key
            ? nearby.FirstOrDefault(n => n.ScenarioInstance == key.Scenario && n.ActorId == key.Actor)
            : null;

        if (actor == null) {
            if (_selected != null) {
                IsOpen = false;
                _selected = null;
                _reply = null;
                return;
            }
            ImGui.TextWrapped("Choose someone to speak with.");
            if (nearby.Count == 0)
                ImGui.TextWrapped("No available conversations. Save and close the scenario editor, then approach a stationary actor with dialogue.");
            foreach (var npc in nearby) {
                ImGui.TextUnformatted($"{npc.Name} ({npc.Distance:0.0}y)");
                ImGui.SameLine();
                if (ImGui.SmallButton($"Talk##{npc.ScenarioInstance}_{npc.ActorId}"))
                    OpenNpc(npc);
            }
            return;
        }

        if (_opening) {
            _opening = false;
            var viewport = ImGui.GetMainViewport();
            var width = MathF.Min(620, viewport.Size.X * 0.85f);
            ImGui.SetWindowSize(new Vector2(width, 200));
            ImGui.SetWindowPos(viewport.Pos + new Vector2((viewport.Size.X - width) / 2, viewport.Size.Y * 0.70f));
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
            if (!string.IsNullOrWhiteSpace(actor.Greeting)) {
                ImGui.TextWrapped(actor.Greeting);
                ImGui.Spacing();
            }
            for (int index = 0; index < actor.Options.Count; index++) {
                var option = actor.Options[index];
                ImGui.TextWrapped(option.Question);
                if (ImGui.SmallButton($"Ask##{index}"))
                    _reply = option;
            }
        }

        if (ImGui.Button(actor.Options.Count == 0 ? "Close" : "End conversation")) {
            _selected = null;
            _reply = null;
            IsOpen = false;
        }
    }
}
