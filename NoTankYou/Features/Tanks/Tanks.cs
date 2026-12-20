using System;
using System.Linq;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game.Character;
using FFXIVClientStructs.FFXIV.Client.Game.Group;
using FFXIVClientStructs.Interop;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Controls.Builders;
using Lumina.Excel.Sheets;
using NoTankYou.Classes;
using NoTankYou.Enums;

namespace NoTankYou.Features.Tanks;

public class Tanks : Module<TanksConfig> {
    public override ModuleInfo ModuleInfo => new() {
        DisplayName = "Tanks",
        FileName = "Tanks",
        Type = ModuleType.ClassFeatures,
        IconId = 62019,
    };

    private readonly uint[] tankStanceIdArray = [
        .. IDataManager.Get().GetExcelSheet<Status>()
            .Where(status => status is { InflictedByActor: true, CanStatusOff: true, IsPermanent: true, ParamModifier: 500, PartyListPriority: 0 })
            .Select(status => status.RowId),
    ];

    private const byte MinimumLevel = 10;

    protected override unsafe bool ShouldEvaluateWarnings(BattleChara* character) {
        if (ModuleConfig.DisableInAlliance && IDataManager.Get().CurrentDutyType is DutyType.Alliance) return false;
        if (!character->IsTank) return false;
        if (character->Level < MinimumLevel) return false;

        return true;
    }

    protected override unsafe void EvaluateWarnings(BattleChara* character) {
        if (GroupManager.Instance()->MainGroup.MemberCount is 0) {
            if (character->MissingStatus(tankStanceIdArray)) {
                GenerateWarning(GetActionIdForClass(character->ClassJob), "Missing Tank Stance", character);
            }
        }
        else {
            if (ModuleConfig.CheckAllianceTanks && IDataManager.Get().CurrentDutyType is DutyType.Alliance) {
                if (!AllianceMembers.Any(MemberHasTankStance) && !PartyMembers.Any(MemberHasTankStance)) {
                    GenerateWarning(GetActionIdForClass(character->ClassJob), "Alliance Missing Tank Stance", character);
                }
            }
            else {
                if (!PartyMembers.Any(MemberHasTankStance)) {
                    GenerateWarning(GetActionIdForClass(character->ClassJob), "Party Missing Tank Stance", character);
                }
            }
        }
    }

    private unsafe bool MemberHasTankStance(Pointer<BattleChara> member)
        => member.Value is not null && member.Value->IsTank && member.Value->HasStatus(tankStanceIdArray);

    private static uint GetActionIdForClass(byte classJob) => classJob switch {
        1 or 19 => 28u,
        3 or 21 => 48u,
        32 => 3629u,
        37 => 16142u,
        _ => throw new ArgumentOutOfRangeException(nameof(classJob), classJob, null),
    };

    protected override void BuildModuleConfigUi(NodeBuilder builder) => builder
        .Spacer(10.0f)
        .CategoryLabel("Module Settings", label => label.AlignmentType = AlignmentType.Bottom)
        .Separator()
        .CheckboxRow("Disable in Alliance Raids", ModuleConfig.DisableInAlliance, newValue => {
            ModuleConfig.DisableInAlliance = newValue;
            ModuleConfig.MarkDirty();
        })
        .CheckboxRow("Check Alliance Tanks", ModuleConfig.CheckAllianceTanks, newValue => {
            ModuleConfig.CheckAllianceTanks = newValue;
            ModuleConfig.MarkDirty();
        });
}
