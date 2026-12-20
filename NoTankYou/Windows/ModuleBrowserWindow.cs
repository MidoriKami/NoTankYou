using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Controls.Builders;
using KamiToolKit.Core.Enums;
using KamiToolKit.Core.Extensions;
using KamiToolKit.Core.Primitives;
using KamiToolKit.UI.Nodes.Layout;
using Lumina.Text.ReadOnly;
using NoTankYou.Classes;
using NoTankYou.CustomNodes;
using NoTankYou.Enums;

namespace NoTankYou.Windows;

public class ModuleBrowserWindow : NativeAddon {
    private ModuleInfoNode? moduleInfoNode;
    private ListNode<LoadedModule, ModuleListItemNode>? displayListNode;
    private ListNode<LoadedModule, ModuleListItemNode>? featuresListNode;
    private ListNode<LoadedModule, ModuleListItemNode>? otherListNode;

    private List<LoadedModule>? allModules;
    private Regex? searchRegex;

    protected override unsafe void OnSetup(AtkUnitBase* addon, Span<AtkValue> values) {
        allModules = System.ModuleManager.LoadedModules ?? [];

        NativeUiBuilder.Create(ContentSize, ContentStartPosition, buildAction => buildAction
            .Search(OnSearchUpdated)
            .RatioSplit([0.35f, 0.65f],
                configure: configureSplitNode => {
                    configureSplitNode.FitContents = false;
                    configureSplitNode.LayoutFill = LayoutFill.Both;
                },
                sectionBuildActions: [
                    BuildSelectionArea,
                    BuildInfoArea,
                ]))
            .AttachNode(this);
    }

    private void BuildSelectionArea(NodeBuilder leftSplit) => leftSplit
    .FittedContent(contentBuilder => contentBuilder
        .TabbedContent(tabBuilder => tabBuilder
            .AddTab("Features", featuresTab => featuresTab
                .Spacer(10.0f)
                .List(GetModules(ModuleType.ClassFeatures), OnModuleSelected, out featuresListNode, configureList => {
                    configureList.ItemSpacing = 4.0f;
                    configureList.ShowSeparators = true;
                }))
            .AddTab("Other", otherTab => otherTab
                .Spacer(10.0f)
                .List(GetModules(ModuleType.OtherFeatures), OnModuleSelected, out otherListNode, configureList => {
                    configureList.ItemSpacing = 4.0f;
                    configureList.ShowSeparators = true;
                }))
            .AddTab("Display", displayTab => displayTab
                .Spacer(10.0f)
                .List(GetModules(ModuleType.WarningDisplays), OnModuleSelected, out displayListNode, configureList => {
                    configureList.ItemSpacing = 4.0f;
                    configureList.ShowSeparators = true;
                }))));

    private void BuildInfoArea(NodeBuilder rightSplit) => rightSplit
            .AddNode(moduleInfoNode = new ModuleInfoNode());

    protected override unsafe void OnFinalize(AtkUnitBase* addon) {
        base.OnFinalize(addon);

        displayListNode = null;
        featuresListNode = null;
        otherListNode = null;
        moduleInfoNode = null;
        allModules = null;
        searchRegex = null;
    }

    private void OnSearchUpdated(ReadOnlySeString searchTerm) {
        searchRegex = searchTerm.AsRegex();

        displayListNode?.Options = GetModules(ModuleType.WarningDisplays);
        featuresListNode?.Options = GetModules(ModuleType.ClassFeatures);
        otherListNode?.Options = GetModules(ModuleType.OtherFeatures);
    }

    private List<LoadedModule> GetModules(ModuleType type) => [
        .. (allModules ?? []).Where(module => module.FeatureBase.ModuleInfo.Type == type)
            .Where(module => searchRegex is null || searchRegex.IsMatch(module.FeatureBase.ModuleInfo.DisplayName)),
    ];

    private void OnModuleSelected(LoadedModule? obj) {
        moduleInfoNode?.SetModule(obj);
    }

    protected override unsafe void OnUpdate(AtkUnitBase* addon) {
        if (System.ModuleManager.IsUnloading) return;

        displayListNode?.Update();
        featuresListNode?.Update();
        otherListNode?.Update();
        moduleInfoNode?.Update();
    }
}
