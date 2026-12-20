using System.Collections.Generic;
using System.Threading.Tasks;
using FFXIVClientStructs.FFXIV.Client.Game.Character;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Controls.Builders;
using NoTankYou.Classes;
using NoTankYou.Enums;

namespace NoTankYou.Features.Gatherers;

public class Gatherers : Module<GatherersConfig> {
    public override ModuleInfo ModuleInfo => new() {
        DisplayName = "Gatherers",
        FileName = "Gatherers",
        IconId = 62017,
        Type = ModuleType.OtherFeatures,
    };

    private const byte MinerClassJobId = 16;
    private const byte BotanistClassJobId = 17;
    private const byte FisherClassJobId = 18;

    private record GathererJobData(uint ClassJob, uint MinLevel, uint StatusId, uint ActionId);

    private readonly List<GathererJobData> data = [
        new(MinerClassJobId, 1, 225, 227),
        new(MinerClassJobId, 46, 222, 238),
        new(BotanistClassJobId, 1, 217, 210),
        new(BotanistClassJobId, 46, 221, 221),
        new(FisherClassJobId, 61, 1166, 7903),
        new(FisherClassJobId, 65, 1173, 7911),
        new(FisherClassJobId, 50, 805, 4101),
    ];

    protected override Task MigrateConfig() {
        ModuleConfig.WaitForDutyStart = false;
        ModuleConfig.DutiesOnly = false;
        ModuleConfig.SoloMode = false;

        return Task.CompletedTask;
    }

    protected override unsafe bool ShouldEvaluateWarnings(BattleChara* character)
        => character->ClassJob is 16 or 17 or 18;

    protected override unsafe void EvaluateWarnings(BattleChara* character) {
        foreach (var jobData in data) {
            if (!ModuleConfig.Miner && jobData.ClassJob is MinerClassJobId) continue;
            if (!ModuleConfig.Botanist && jobData.ClassJob is BotanistClassJobId) continue;
            if (!ModuleConfig.Fisher && jobData.ClassJob is FisherClassJobId) continue;

            // Collectors Glove
            if (jobData.StatusId is 805 && (!ModuleConfig.CollectorsGlove || character->ClassJob is not FisherClassJobId)) continue;

            if (character->Level >= jobData.MinLevel && character->MissingStatus(jobData.StatusId)) {
                GenerateWarning(jobData.ActionId, "Status Missing", character);
            }
        }
    }

    protected override void BuildConfigUi(NodeBuilder builder) => builder
        .Spacer(10.0f)
        .CategoryLabel("General Settings", label => label.AlignmentType = AlignmentType.Bottom)
        .Separator()
        .CheckboxRow("Disable in Sanctuaries", ConfigBase.DisableInSanctuary, newValue => {
            ConfigBase.DisableInSanctuary = newValue;
            ConfigBase.MarkDirty();
        })
        .CheckboxRow("Only Check Self", ConfigBase.SoloMode, newValue => {
            ConfigBase.SoloMode = newValue;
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

    protected override void BuildModuleConfigUi(NodeBuilder builder) => builder
        .Spacer(10.0f)
        .CategoryLabel("Module Settings", label => label.AlignmentType = AlignmentType.Bottom)
        .Separator()
        .CheckboxRow("Miner", ModuleConfig.Miner, newValue => {
            ModuleConfig.Miner = newValue;
            ModuleConfig.MarkDirty();
        })
        .CheckboxRow("Botanist", ModuleConfig.Botanist, newValue => {
            ModuleConfig.Botanist = newValue;
            ModuleConfig.MarkDirty();
        })
        .CheckboxRow("Fisher", ModuleConfig.Fisher, newValue => {
            ModuleConfig.Fisher = newValue;
            ModuleConfig.MarkDirty();
        })
        .CheckboxRow("Collectors Glove", ModuleConfig.CollectorsGlove, newValue => {
            ModuleConfig.CollectorsGlove = newValue;
            ModuleConfig.MarkDirty();
        });
}
