using System;
using Dalamud.Game.ClientState.JobGauge.Types;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game.Character;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Controls.Builders;
using NoTankYou.Classes;
using NoTankYou.Enums;

namespace NoTankYou.Features.Pictomancer;

public class Pictomancer : Module<PictomancerConfig> {
    public override ModuleInfo ModuleInfo => new() {
        DisplayName = "Pictomancer",
        FileName = "Pictomancer",
        IconId = 62042,
        Type = ModuleType.ClassFeatures,
    };

    private const byte PictoClassJobId = 42;
    private const uint MinimumLevel = 30;

    private const uint CreatureMinimumLevel = 30;
    private const uint CreatureActionId = 34664;

    private const uint WeaponMinimumLevel = 50;
    private const uint WeaponActionId = 34668;

    private const uint LandscapeMinimumLevel = 70;
    private const uint LandscapeActionId = 34669;

    private DateTime lastCombatTime = DateTime.UtcNow;

    protected override unsafe bool ShouldEvaluateWarnings(BattleChara* character) {
        if (character->ObjectIndex is not 0) return false;
        if (character->ClassJob is not PictoClassJobId) return false;
        if (character->Level < MinimumLevel) return false;

        return true;
    }

    protected override unsafe void EvaluateWarnings(BattleChara* character) {
        if (ICondition.Get().IsInCombat) lastCombatTime = DateTime.UtcNow;

        if (DateTime.UtcNow - lastCombatTime <= TimeSpan.FromSeconds(ModuleConfig.WarningDelay)) return;

        if (character->Level >= CreatureMinimumLevel && !IJobGauges.Get().Get<PCTGauge>().CreatureMotifDrawn) {
            GenerateWarning(CreatureActionId, "Creature Motif", character);
        }

        if (character->Level >= WeaponMinimumLevel && !IJobGauges.Get().Get<PCTGauge>().WeaponMotifDrawn) {
            GenerateWarning(WeaponActionId, "Weapon Motif", character);
        }

        if (character->Level >= LandscapeMinimumLevel && !IJobGauges.Get().Get<PCTGauge>().LandscapeMotifDrawn) {
            GenerateWarning(LandscapeActionId, "Landscape Motif", character);
        }
    }

    protected override void BuildModuleConfigUi(NodeBuilder builder) => builder
        .Spacer(10.0f)
        .CategoryLabel("Module Settings", label => label.AlignmentType = AlignmentType.Bottom)
        .Separator()
        .InputIntRow("Warning Delay Time (s)", ModuleConfig.WarningDelay, 0, int.MaxValue, newValue => {
            ModuleConfig.WarningDelay = newValue;
            ModuleConfig.MarkDirty();
        });
}
