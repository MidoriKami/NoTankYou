using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Plugin.Services;
using Dalamud.Utility;
using FFXIVClientStructs.FFXIV.Client.Enums;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.Character;
using FFXIVClientStructs.FFXIV.Client.Game.Object;
using FFXIVClientStructs.FFXIV.Client.Game.UI;
using FFXIVClientStructs.FFXIV.Component.GUI;
using FFXIVClientStructs.Interop;
using KamiToolKit.Controls.Builders;
using Action = Lumina.Excel.Sheets.Action;

namespace NoTankYou.Classes;

public abstract class ModuleBase : FeatureBase {

    public abstract ConfigBase ConfigBase { get; }

    public readonly List<WarningInfo> ActiveWarnings = [];

    public bool HasWarnings => ActiveWarnings.Count is not 0;

    protected List<Pointer<BattleChara>> BattleCharacters = [];
    protected List<Pointer<BattleChara>> PartyMembers = [];
    protected List<Pointer<BattleChara>> AllianceMembers = [];

    protected sealed override Task OnFeatureEnable() => Task.CompletedTask;
    protected sealed override Task OnFeatureDisable() => Task.CompletedTask;

    protected abstract unsafe bool ShouldEvaluateWarnings(BattleChara* character);
    protected abstract unsafe void EvaluateWarnings(BattleChara* character);

    private readonly HashSet<ulong> suppressedObjectIds = [];
    private readonly Dictionary<ulong, Stopwatch> suppressionTimer = new();
    private readonly DeathTracker deathTracker = new();

    protected override async Task OnFeatureLoad()
        => await MigrateConfig();

    // Optional method to fix certain config issues.
    protected virtual Task MigrateConfig() => Task.CompletedTask;

    protected sealed override unsafe void OnFeatureUpdate() {
        if (ConfigBase.SavePending) {
            IPluginLog.Get().Debug($"Saving {ModuleInfo.DisplayName} config");
            Task.Run(ConfigBase.Save);
        }

        ActiveWarnings.Clear();
        BattleCharacters.Clear();
        PartyMembers.Clear();
        AllianceMembers.Clear();

        if (!IsEnabled) return;
        if (IClientState.Get().IsPvPExcludingDen) return;
        if (ICondition.Get().IsCrossWorld) return;
        if (ICondition.Get().IsInCutsceneOrQuestEvent) return;
        if (IsProhibitedTerritoryIntendedUse()) return;
        if (ConfigBase.DisableInSanctuary && TerritoryInfo.Instance()->InSanctuary) return;
        if (ConfigBase.WaitForDutyStart && ICondition.Get().IsBoundByDuty && !IDutyState.Get().IsDutyStarted) return;
        if (ConfigBase.DutiesOnly && !ICondition.Get().IsBoundByDuty) return;

        // Collect the battle character pointers for use in each module's logic.
        foreach (var characterEntry in CharacterManager.Instance()->BattleCharas) {
            if (characterEntry.Value is null) continue;
            if (characterEntry.Value->ObjectKind is not ObjectKind.Pc) continue;
            if (!characterEntry.Value->GetIsTargetable()) continue;

            BattleCharacters.Add(characterEntry);

            if (characterEntry.Value->IsPartyMember) {
                PartyMembers.Add(characterEntry);
            }

            if (characterEntry.Value->IsAllianceMember) {
                AllianceMembers.Add(characterEntry);
            }
        }

        foreach (var characterEntry in BattleCharacters) {
            var battleCharacter = characterEntry.Value;
            if (battleCharacter is null) continue;

            if (ConfigBase.SoloMode && battleCharacter->ObjectIndex is not 0) continue;
            if (ConfigBase.PartyMembersOnly && !battleCharacter->IsPartyMember && battleCharacter->ObjectIndex is not 0) continue;

            ProcessPlayer(battleCharacter);
        }
    }

    private unsafe void ProcessPlayer(BattleChara* character) {
        if (character->EntityId is 0xE0000000 or 0) return;
        if (HasDisallowedCondition()) return;
        if (character->HasStatus(1534)) return; // Is Role-Playing Status
        if (deathTracker.IsDead(character)) return;
        if (!ShouldEvaluateWarnings(character)) return;
        if (suppressedObjectIds.Contains(character->EntityId)) return;

        EvaluateWarnings(character);
        EvaluateAutoSuppression(character);
    }

    protected unsafe void GenerateWarning(uint actionId, string warningText, BattleChara* battleChara) => ActiveWarnings.Add(new WarningInfo {
        Priority = ConfigBase.Priority,
        IconId = IDataManager.Get().GetExcelSheet<Action>().GetRow(actionId).Icon,
        ActionId = actionId,
        IconLabel = IDataManager.Get().GetExcelSheet<Action>().GetRow(actionId).Name.ToString(),
        Message = ConfigBase.CustomWarningText.IsNullOrEmpty() ? warningText : ConfigBase.CustomWarningText,
        SourceCharacter = battleChara,
        SourceModule = ModuleInfo.DisplayName,
        ModuleIcon = ModuleInfo.IconId,
    });

    protected unsafe void GenerateWarning(uint iconId, string iconLabel, string warningText, BattleChara* battleChara) => ActiveWarnings.Add(new WarningInfo {
        Priority = ConfigBase.Priority,
        IconId = iconId,
        ActionId = 0,
        IconLabel = iconLabel,
        Message = ConfigBase.CustomWarningText.IsNullOrEmpty() ? warningText : ConfigBase.CustomWarningText,
        SourceCharacter = battleChara,
        SourceModule = ModuleInfo.DisplayName,
        ModuleIcon = ModuleInfo.IconId,
    });

    private unsafe void EvaluateAutoSuppression(BattleChara* character) {
        if (!ConfigBase.AutoSuppress) return;

        // Do not allow auto suppression for the user.
        if (character->ObjectIndex is 0) return;

        suppressionTimer.TryAdd(character->EntityId, Stopwatch.StartNew());
        if (!suppressionTimer.TryGetValue(character->EntityId, out var timer)) return;

        if (HasWarnings) {
            if (timer.Elapsed.TotalSeconds >= ConfigBase.AutoSuppressTime) {
                suppressedObjectIds.Add(character->EntityId);
                IPluginLog.Get().Warning($"[{Name}]: Adding {character->GetName()} to auto-suppression list");
            }
        }
        else {
            timer.Restart();
        }
    }

    private static unsafe bool IsProhibitedTerritoryIntendedUse() => GameMain.Instance()->CurrentTerritoryIntendedUseId switch {
        TerritoryIntendedUse.Bozja => true,
        TerritoryIntendedUse.OccultCrescent => true,
        TerritoryIntendedUse.Eureka => true,
        _ => false,
    };

    private static bool HasDisallowedCondition()
        => ICondition.Get().Any(ConditionFlag.Jumping61, ConditionFlag.Transformed, ConditionFlag.InThisState89);

    internal void BuildConfigurationUi(NodeBuilder builder) => builder
        .BuildAction(BuildConfigUi)
        .BuildAction(BuildModuleConfigUi);

    protected virtual void BuildConfigUi(NodeBuilder builder) => builder
        .Spacer(10.0f)
        .CategoryLabel("General Settings", label => label.AlignmentType = AlignmentType.Bottom)
        .Separator()
        .CheckboxRow("Wait for Duty Start", ConfigBase.WaitForDutyStart, newValue => {
            ConfigBase.WaitForDutyStart = newValue;
            ConfigBase.MarkDirty();
        })
        .CheckboxRow("Show in Duties Only", ConfigBase.DutiesOnly, newValue => {
            ConfigBase.DutiesOnly = newValue;
            ConfigBase.MarkDirty();
        })
        .CheckboxRow("Disable in Sanctuaries", ConfigBase.DisableInSanctuary, newValue => {
            ConfigBase.DisableInSanctuary = newValue;
            ConfigBase.MarkDirty();
        })
        .CheckboxRow("Only Check Self", ConfigBase.SoloMode, newValue => {
            ConfigBase.SoloMode = newValue;
            ConfigBase.MarkDirty();
        })
        .CheckboxRow("Exclude Non-Party Members", ConfigBase.PartyMembersOnly, newValue => {
            ConfigBase.PartyMembersOnly = newValue;
            ConfigBase.MarkDirty();
        })
        .CheckboxRow("Enable Warning Auto-Suppression", ConfigBase.AutoSuppress, newValue => {
            ConfigBase.AutoSuppress = newValue;
            ConfigBase.MarkDirty();
        }, configureCheckbox: checkbox => {
            checkbox.TextTooltip = "After the specified amount of time has elapsed, automatically suppresses warnings for players.";
        })
        .InputIntRow("Auto-Suppression Time (s)", ConfigBase.AutoSuppressTime, 5, 600, newValue => {
            ConfigBase.AutoSuppressTime = newValue;
            ConfigBase.MarkDirty();
        })
        .InputIntRow("Priority", ConfigBase.Priority, -64, 64, newValue => {
            ConfigBase.Priority = newValue;
            ConfigBase.MarkDirty();
        })
        .InputTextRow("Custom Warning Text", newString => {
            ConfigBase.CustomWarningText = newString.ToString();
            ConfigBase.MarkDirty();
        }, ConfigBase.CustomWarningText, configureInput: input => {
            input.PlaceholderString = "Custom Warning Text";
        });

    protected virtual void BuildModuleConfigUi(NodeBuilder builder) { }
}
