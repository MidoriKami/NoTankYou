using System.Collections.Generic;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.Character;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Controls.Builders;
using Lumina.Excel.Sheets;

namespace NoTankYou.Classes;

public abstract class ConsumableModuleBase : Module<ConsumableModuleConfig> {
    protected abstract uint IconId { get; }
    protected abstract string IconLabel { get; }
    protected abstract uint StatusId { get; }

    protected override unsafe bool ShouldEvaluateWarnings(BattleChara* character) {
        if (ModuleConfig.SuppressInCombat && ICondition.Get().IsInCombat) return false;

        if (ModuleConfig.SavageFilter || ModuleConfig.UltimateFilter || ModuleConfig.ExtremeUnrealFilter || ModuleConfig.CriterionFilter || ModuleConfig.ChaoticFilter) {
            var allowedZones = new List<DutyType>();

            if (ModuleConfig.SavageFilter) allowedZones.Add(DutyType.Savage);
            if (ModuleConfig.UltimateFilter) allowedZones.Add(DutyType.Ultimate);
            if (ModuleConfig.ExtremeUnrealFilter) allowedZones.Add(DutyType.Extreme);
            if (ModuleConfig.ExtremeUnrealFilter) allowedZones.Add(DutyType.Unreal);
            if (ModuleConfig.CriterionFilter) allowedZones.Add(DutyType.Criterion);
            if (ModuleConfig.ChaoticFilter) allowedZones.Add(DutyType.ChaoticAlliance);

            var currentCfc = IDataManager.Get().GetExcelSheet<ContentFinderCondition>().GetRow(GameMain.Instance()->CurrentContentFinderConditionId);
            if (currentCfc.RowId is 0) return false;

            var currentDutyType = IDataManager.Get().GetDutyType(currentCfc);
            if (!allowedZones.Contains(currentDutyType)) return false;
        }

        return true;
    }

    protected override unsafe void EvaluateWarnings(BattleChara* character) {
        var wellFedStatusIndex = character->StatusManager.GetStatusIndex(StatusId);
        if (wellFedStatusIndex is -1) {
            GenerateWarning(IconId, IconLabel, $"Missing {IconLabel}", character);
            return;
        }

        var statusTimeRemaining = character->StatusManager.GetRemainingTime(wellFedStatusIndex);

        if (statusTimeRemaining < ModuleConfig.EarlyWarningTime) {
            if (ModuleConfig is { ShowTimeRemaining: true } && statusTimeRemaining is not 0) {
                GenerateWarning(IconId, IconLabel, $"{IconLabel} Expiring ({statusTimeRemaining:N0}s)", character);
            }
            else {
                GenerateWarning(IconId, IconLabel, $"{IconLabel} Expiring", character);
            }
        }
    }

    protected override void BuildModuleConfigUi(NodeBuilder builder) => builder
        .Spacer(10.0f)
        .CategoryLabel("Module Settings", label => label.AlignmentType = AlignmentType.Bottom)
        .Separator()
        .CheckboxRow("Suppress in Combat", ModuleConfig.SuppressInCombat, newValue => {
            ModuleConfig.SuppressInCombat = newValue;
            ModuleConfig.MarkDirty();
        })
        .CheckboxRow("Show time Remaining", ModuleConfig.ShowTimeRemaining, newValue => {
            ModuleConfig.ShowTimeRemaining = newValue;
            ModuleConfig.MarkDirty();
        })
        .InputIntRow("Early Warning Time (s)", ModuleConfig.EarlyWarningTime, 0, int.MaxValue, newValue => {
            ModuleConfig.EarlyWarningTime = newValue;
            ModuleConfig.MarkDirty();
        })
        .Spacer(10.0f)
        .CategoryLabel("Duty Type Filters", label => {
            label.AlignmentType = AlignmentType.Bottom;
            label.TextTooltip = "Enabling any of these will cause warnings to only appear while in the selected content types.";
        })
        .Separator()
        .CheckboxRow("Savage", ModuleConfig.SavageFilter, newValue => {
            ModuleConfig.SavageFilter = newValue;
            ModuleConfig.MarkDirty();
        })
        .CheckboxRow("Ultimate", ModuleConfig.UltimateFilter, newValue => {
            ModuleConfig.UltimateFilter = newValue;
            ModuleConfig.MarkDirty();
        })
        .CheckboxRow("Extreme/Unreal", ModuleConfig.ExtremeUnrealFilter, newValue => {
            ModuleConfig.ExtremeUnrealFilter = newValue;
            ModuleConfig.MarkDirty();
        })
        .CheckboxRow("Criterion", ModuleConfig.CriterionFilter, newValue => {
            ModuleConfig.CriterionFilter = newValue;
            ModuleConfig.MarkDirty();
        })
        .CheckboxRow("Chaotic", ModuleConfig.ChaoticFilter, newValue => {
            ModuleConfig.ChaoticFilter = newValue;
            ModuleConfig.MarkDirty();
        });
}
