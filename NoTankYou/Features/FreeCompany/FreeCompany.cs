using System.Linq;
using System.Threading.Tasks;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game.Character;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Controls.Builders;
using Lumina.Excel.Sheets;
using NoTankYou.Classes;
using NoTankYou.Enums;

namespace NoTankYou.Features.FreeCompany;

public class FreeCompany : Module<FreeCompanyConfig> {
    public override ModuleInfo ModuleInfo => new() {
        DisplayName = "Free Company",
        FileName = "FreeCompany",
        IconId = 60460,
        Type = ModuleType.OtherFeatures,
    };

    private const uint FreeCompanyActionId = 43;
    private readonly uint freeCompanyIconId = (uint)IDataManager.Get().GetExcelSheet<CompanyAction>().GetRow(FreeCompanyActionId).Icon;

    private readonly uint[] statusList = [
        .. IDataManager.Get().GetExcelSheet<Status>()
            .Where(status => status.IsFcBuff)
            .Select(status => status.RowId),
    ];

    protected override Task MigrateConfig() {
        ModuleConfig.DisableInSanctuary = false;
        ModuleConfig.WaitForDutyStart = false;
        ModuleConfig.DutiesOnly = false;
        ModuleConfig.SoloMode = false;

        return Task.CompletedTask;
    }

    protected override unsafe bool ShouldEvaluateWarnings(BattleChara* character) {
        if (ICondition.Get().IsBoundByDuty) return false;
        if (character->ObjectIndex is not 0) return false;
        if (character->HomeWorld != character->CurrentWorld) return false;

        return true;
    }

    protected override unsafe void EvaluateWarnings(BattleChara* character) {
        switch (ModuleConfig.Mode) {
            case FreeCompanyMode.Any when character->MissingStatus(statusList):
            case FreeCompanyMode.Specific when ModuleConfig.BuffCount is 1 && ModuleConfig.PrimaryBuff is not 0 ? character->MissingStatus(ModuleConfig.PrimaryBuff) : character->MissingStatus(ModuleConfig.SecondaryBuff):
            case FreeCompanyMode.Specific when ModuleConfig.BuffCount is 2 && (character->MissingStatus(ModuleConfig.PrimaryBuff) || character->MissingStatus(ModuleConfig.SecondaryBuff)):
                GenerateWarning(freeCompanyIconId, string.Empty, "Free Company Action", character);
                break;
        }
    }

    protected override void BuildConfigUi(NodeBuilder builder) => builder
        .Spacer(10.0f)
        .CategoryLabel("General Settings", label => label.AlignmentType = AlignmentType.Bottom)
        .Separator()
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

    protected override void BuildModuleConfigUi(NodeBuilder builder) => builder
        .ComboRow("Warning Mode", ModuleConfig.Mode, newOption => {
            ModuleConfig.Mode = newOption;
            ModuleConfig.MarkDirty();
        }, configureCombo: combo => {
            combo.TextTooltip = "When in 'Any' mode, warnings will be shown until you have any Free Company buff\n" +
                                "When in 'Specific' mode, warnings will be shown until have all the buffs selected below";
        })
        .Spacer(10.0f)
        .CategoryLabel("Status Selection", label => label.AlignmentType = AlignmentType.Bottom)
        .Separator()
        .Spacer(4.0f)
        .ComboRow("Primary Status", [
            IDataManager.Get().GetExcelSheet<Status>().GetRow(0),
            .. IDataManager.Get().GetExcelSheet<Status>().Where(status => status.IsFcBuff)
        ], IDataManager.Get().GetExcelSheet<Status>().GetRow(ModuleConfig.PrimaryBuff), newOption => {
            ModuleConfig.PrimaryBuff = newOption.RowId;
            ModuleConfig.MarkDirty();
        }, status => status.RowId is 0 ? "None" : status.Name.ToString(), configureCombo: combo => {
            combo.MaxListOptions = 10;
        })
        .ComboRow("Secondary Status", [
            IDataManager.Get().GetExcelSheet<Status>().GetRow(0),
            .. IDataManager.Get().GetExcelSheet<Status>().Where(status => status.IsFcBuff)
        ], IDataManager.Get().GetExcelSheet<Status>().GetRow(ModuleConfig.SecondaryBuff), newOption => {
            ModuleConfig.SecondaryBuff = newOption.RowId;
            ModuleConfig.MarkDirty();
        }, status => status.RowId is 0 ? "None" : status.Name.ToString(), configureCombo: combo => {
            combo.MaxListOptions = 10;
        });
}
