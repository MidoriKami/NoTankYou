using System.Numerics;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Controls.Builders;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Nodes.Components;
using KamiToolKit.UI.Nodes.Layout;
using NoTankYou.Enums;

namespace NoTankYou.Features.PartyList;

public class PartyListConfigNode : ResNode {
    private readonly ScrollingNode<VerticalListNode> listNode;
    private readonly VerticalListNode contentNode;

    public PartyListConfigNode(PartyList module) {
        var contentBuilder = new NodeBuilder<VerticalListNode>();
        BuildFeatureConfiguration(contentBuilder, module);
        BuildDisplayStyle(contentBuilder, module);
        BuildModuleBlacklist(contentBuilder, module);

        contentNode = contentBuilder.Build();
        contentNode.FitContents = true;
        contentNode.ItemSpacing = 3.0f;

        listNode = new ScrollingNode<VerticalListNode>(contentNode) {
            AutoHideScrollBar = true,
        };
        listNode.AttachNode(this);
    }

    private static void BuildFeatureConfiguration(NodeBuilder<VerticalListNode> contentBuilder, PartyList module) => contentBuilder
        .Spacer(10.0f)
        .CategoryLabel("Feature Configuration", label => label.AlignmentType = AlignmentType.Bottom)
        .Separator()
        .CheckboxRow("Only Show Warnings for Yourself", module.Config.SoloMode, newValue => {
            module.Config.SoloMode = newValue;
            module.Config.MarkDirty();
        })
        .CheckboxRow("Sample Mode", System.WarningController.SampleModeEnabled, newValue => System.WarningController.ToggleSampleMode(newValue));

    private static void BuildDisplayStyle(NodeBuilder<VerticalListNode> contentBuilder, PartyList module) => contentBuilder
        .Spacer(10.0f)
        .CategoryLabel("Display Style", label => label.AlignmentType = AlignmentType.Bottom)
        .Separator()
        .ColorEditRow("Background Color", module.Config.GlowColor, new Vector4(0.90f, 0.5f, 0.5f, 1.0f), newColor => {
            module.Config.GlowColor = newColor;
            module.Config.MarkDirty();
        }, onColorPreviewed: previewColor => {
            module.Config.GlowColor = previewColor;
        })
        .CheckboxRow("Show Background", module.Config.ShowGlow, newValue => {
            module.Config.ShowGlow = newValue;
            module.Config.MarkDirty();
        })
        .CheckboxRow("Show Icon", module.Config.ShowIcon, newValue => {
            module.Config.ShowIcon = newValue;
            module.Config.MarkDirty();
        })
        .CheckboxRow("Enable Animations", module.Config.Animation, newValue => {
            module.Config.Animation = newValue;
            module.Config.MarkDirty();
        })
        .CheckboxRow("Use Module Icon", module.Config.UseModuleIcons, newValue => {
            module.Config.UseModuleIcons = newValue;
            module.Config.MarkDirty();
        })
        .CheckboxRow("Show Tooltips", module.Config.Tooltips, newValue => {
            module.Config.Tooltips = newValue;
            module.Config.MarkDirty();
        });

    private static void BuildModuleBlacklist(NodeBuilder<VerticalListNode> contentBuilder, PartyList module) {
        contentBuilder
            .Spacer(10.0f)
            .CategoryLabel("Module Blacklist", label => {
                label.AlignmentType = AlignmentType.Bottom;
                label.TextTooltip = "Warnings for the selected modules will not be shown in the Party List overlay.";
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
    }

    protected override void OnSizeChanged() {
        base.OnSizeChanged();

        listNode.Size = Size;
        contentNode.UpdateLayout();
        listNode.UpdateLayout();
    }
}
