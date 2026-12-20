using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Controls.Builders;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Nodes.Components;
using KamiToolKit.UI.Nodes.Layout;
using NoTankYou.Enums;

namespace NoTankYou.Features.WarningBanner;

public class WarningBannerConfigNode : ResNode {
    private readonly ScrollingNode<VerticalListNode> listNode;
    private readonly VerticalListNode contentNode;
    private CheckboxNode sampleModeCheckboxNode = null!;
    private bool sampleModeWasEnabledBeforeMoving;

    public WarningBannerConfigNode(WarningBanner module) {
        var contentBuilder = new NodeBuilder<VerticalListNode>();
        contentBuilder
            .Spacer(10.0f)
            .CategoryLabel("Feature Configuration", label => label.AlignmentType = AlignmentType.Bottom)
            .Separator()
            .CheckboxRow("Only Show Warnings for Yourself", module.Config.SoloMode, newValue => {
                module.Config.SoloMode = newValue;
                module.Config.MarkDirty();
            })
            .CheckboxRow("Sample Mode", System.WarningController.SampleModeEnabled, newValue => System.WarningController.ToggleSampleMode(newValue), out sampleModeCheckboxNode)
            .ComboRow("Display Mode", module.Config.DisplayMode, newValue => {
                module.Config.DisplayMode = newValue;
                module.Config.MarkDirty();
            })
            .Spacer(10.0f)
            .CategoryLabel("Positioning", label => label.AlignmentType = AlignmentType.Bottom)
            .Separator()
            .CheckboxRow("Enable Moving", module.Config.EnableMoving, newValue => {
                module.Config.EnableMoving = newValue;
                if (newValue) {
                    sampleModeWasEnabledBeforeMoving = System.WarningController.SampleModeEnabled;
                    System.WarningController.ToggleSampleMode(true);
                    sampleModeCheckboxNode.SetValueSilent(true);
                }
                else if (!sampleModeWasEnabledBeforeMoving) {
                    System.WarningController.ToggleSampleMode(false);
                    sampleModeCheckboxNode.SetValueSilent(false);
                }
                module.Config.MarkDirty();
            })
            .IntSliderRow("Width", module.Config.Width, 200, 1000, newValue => {
                module.Config.Width = newValue;
                module.Config.MarkDirty();
            }, configureSlider: slider => slider.Step = 5)
            .FloatSliderRow("Scale", module.Config.Scale, 0.5f, 3.0f, newValue => {
                module.Config.Scale = newValue;
                module.Config.MarkDirty();
            })
            .Spacer(10.0f)
            .CategoryLabel("Display Mode", label => label.AlignmentType = AlignmentType.Bottom)
            .Separator()
            .CheckboxRow("Show Warning Shield", module.Config.ShowWarningShield, newValue => {
                module.Config.ShowWarningShield = newValue;
                module.Config.MarkDirty();
            })
            .CheckboxRow("Show Warning Text", module.Config.ShowWarningText, newValue => {
                module.Config.ShowWarningText = newValue;
                module.Config.MarkDirty();
            })
            .CheckboxRow("Show Player Name", module.Config.ShowPlayerName, newValue => {
                module.Config.ShowPlayerName = newValue;
                module.Config.MarkDirty();
            })
            .CheckboxRow("Show Action Name", module.Config.ShowActionName, newValue => {
                module.Config.ShowActionName = newValue;
                module.Config.MarkDirty();
            })
            .CheckboxRow("Show Action Icon", module.Config.ShowActionIcon, newValue => {
                module.Config.ShowActionIcon = newValue;
                module.Config.MarkDirty();
            })
            .CheckboxRow("Enable Animations", module.Config.EnableAnimation, newValue => {
                module.Config.EnableAnimation = newValue;
                module.Config.MarkDirty();
            })
            .CheckboxRow("Enable Action Tooltip", module.Config.EnableActionTooltip, newValue => {
                module.Config.EnableActionTooltip = newValue;
                module.Config.MarkDirty();
            })
            .Spacer(10.0f)
            .CategoryLabel("Module Blacklist", label => {
                label.AlignmentType = AlignmentType.Bottom;
                label.TextTooltip = "Warnings for the selected modules will not be shown in the Warning Banner overlay.";
            })
            .Separator();

        foreach (var loadedModule in System.ModuleManager.LoadedModules ?? []) {
            if (loadedModule.FeatureBase.ModuleInfo.Type is ModuleType.WarningDisplays) {
                continue;
            }

            var moduleName = loadedModule.Name;
            contentBuilder.CheckboxRow(moduleName, module.Config.DisabledModules.Contains(moduleName), newValue => {
                if (newValue) {
                    if (!module.Config.DisabledModules.Contains(moduleName)) {
                        module.Config.DisabledModules.Add(moduleName);
                    }
                }
                else {
                    module.Config.DisabledModules.Remove(moduleName);
                }
                module.Config.MarkDirty();
            });
        }

        contentNode = contentBuilder.Build();
        contentNode.FitContents = true;
        contentNode.ItemSpacing = 3.0f;

        listNode = new ScrollingNode<VerticalListNode>(contentNode) {
            AutoHideScrollBar = true,
        };
        listNode.AttachNode(this);
    }

    protected override void OnSizeChanged() {
        base.OnSizeChanged();

        listNode.Size = Size;
        contentNode.UpdateLayout();
        listNode.UpdateLayout();
    }
}
