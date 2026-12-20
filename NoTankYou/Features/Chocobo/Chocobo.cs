using System.Threading.Tasks;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game.Character;
using FFXIVClientStructs.FFXIV.Client.Game.UI;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Controls.Builders;
using Lumina.Excel.Sheets;
using NoTankYou.Classes;
using NoTankYou.Enums;

namespace NoTankYou.Features.Chocobo;

public class Chocobo : Module<ChocoboConfig> {

    public override ModuleInfo ModuleInfo => new() {
        DisplayName = "Chocobo",
        FileName = "Chocobo",
        IconId = (uint) (62000 + IDataManager.Get().GetExcelSheet<ClassJob>().Count - 2),
        Type = ModuleType.OtherFeatures,
    };

    private static Item GyshalGreensItem => IDataManager.Get().GetExcelSheet<Item>().GetRow(GyshalGreensItemId);

    private const uint GyshalGreensItemId = 4868;
    private readonly uint gyshalGreensIconId = GyshalGreensItem.Icon;
    private readonly string gyshalGreensActionName = GyshalGreensItem.Name.ToString();

    protected override Task MigrateConfig() {
        ModuleConfig.DisableInSanctuary = false;
        ModuleConfig.WaitForDutyStart = false;
        ModuleConfig.DutiesOnly = false;
        ModuleConfig.SoloMode = false;

        return Task.CompletedTask;
    }

    protected override unsafe bool ShouldEvaluateWarnings(BattleChara* character) {
        if (character->ObjectIndex is not 0) return false;
        if (!ICondition.Get().CanSummonChocobo) return false;
        if (ICondition.Get().IsBoundByDuty) return false;
        if (ModuleConfig.DisableInCombat && ICondition.Get().IsInCombat) return false;

        return true;
    }

    protected override unsafe void EvaluateWarnings(BattleChara* character) {
        var timeRemaining = UIState.Instance()->Buddy.CompanionInfo.TimeLeft;

        if (timeRemaining is 0) {
            GenerateWarning(gyshalGreensIconId, gyshalGreensActionName, "Chocobo Missing", character);
        }
        else if (ModuleConfig.EarlyWarningTime is not 0 && timeRemaining <= ModuleConfig.EarlyWarningTime) {
            GenerateWarning(gyshalGreensIconId, gyshalGreensActionName, "Chocobo Expiring", character);
        }
    }

    protected override void BuildConfigUi(NodeBuilder builder) => builder
        .Spacer(10.0f)
        .CategoryLabel("General Settings", label => label.AlignmentType = AlignmentType.Bottom)
        .Separator()
        .InputIntRow("Priority", ModuleConfig.Priority, -64, 64, newValue => {
            ModuleConfig.Priority = newValue;
            ModuleConfig.MarkDirty();
        })
        .InputTextRow("Custom Warning Text", newString => {
            ModuleConfig.CustomWarningText = newString.ToString();
            ModuleConfig.MarkDirty();
        }, ModuleConfig.CustomWarningText, configureInput: input => {
            input.PlaceholderString = "Custom Warning Text";
        });

    protected override void BuildModuleConfigUi(NodeBuilder builder) => builder
        .Spacer(10.0f)
        .CategoryLabel("Module Settings", label => label.AlignmentType = AlignmentType.Bottom)
        .Separator()
        .CheckboxRow("Disable in Combat", ModuleConfig.DisableInCombat, newValue => {
            ModuleConfig.DisableInCombat = newValue;
            ModuleConfig.MarkDirty();
        })
        .InputIntRow("Early Warning Time", ModuleConfig.EarlyWarningTime, 0, int.MaxValue, newValue => {
            ModuleConfig.EarlyWarningTime = newValue;
            ModuleConfig.MarkDirty();
        }, configureInput: input => input.TextTooltip = "Set to 0 to disable early warning feature.");
}
